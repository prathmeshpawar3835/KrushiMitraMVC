using System.Globalization;
using KrushiMitra.Application.Calculators;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace KrushiMitra.Web.Services;

/// <summary>India time, which all reminder timings use whatever the server clock is set to.</summary>
public static class IndiaTime
{
    static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);
    public static DateTime FromUtc(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);
}

/// <summary>Creates a farm's due reminders as Notification rows. Safe to repeat: DedupeKey creates each one once.
/// The key prefix (spray:, day:, wx:, scheme:, price:, anything else = "due") is also the group a farmer can switch off.</summary>
public class ReminderService(AppDbContext db, IStringLocalizer<SharedResource> L, WeatherService weather, MarketDataService market, PlanService plans)
{
    static readonly SemaphoreSlim Gate = new(1, 1); // page visits and the background worker must not both insert the same reminder

    public async Task GenerateAsync(Guid tenantId, string language, string? district, DateTime now, bool fetchOnline, CancellationToken ct = default)
    {
        var (culture, ui) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        await Gate.WaitAsync(ct);
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("en-IN");
            CultureInfo.CurrentUICulture = new CultureInfo(language is "hi" ? "hi-IN" : language is "en" ? "en-IN" : "mr-IN");
            await BuildAsync(tenantId, district, now, fetchOnline, ct);
        }
        finally { CultureInfo.CurrentCulture = culture; CultureInfo.CurrentUICulture = ui; Gate.Release(); }
    }

    IQueryable<T> Own<T>(Guid tenantId) where T : TenantEntity => db.Set<T>().IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == tenantId && !x.IsDeleted);

    async Task BuildAsync(Guid t, string? district, DateTime now, bool fetchOnline, CancellationToken ct)
    {
        if (await db.Tenants.IgnoreQueryFilters().AnyAsync(x => x.Id == t && x.Kind == TenantKind.Admin, ct)) return; // the admin has no farm to remind about
        var today = now.Date;
        var keys = (await db.Notifications.IgnoreQueryFilters().Where(n => n.TenantId == t && n.DedupeKey != null).Select(n => n.DedupeKey!).ToListAsync(ct)).ToHashSet();
        void Add(string key, string title, string body, string kind = "warning")
        { if (keys.Add(key)) db.Notifications.Add(new Notification { TenantId = t, Title = title, Body = body, Kind = kind, DedupeKey = key }); }
        string S(string k, params object[] a) => a.Length == 0 ? L[k].Value : string.Format(CultureInfo.CurrentCulture, L[k].Value, a);
        static string D(DateTime d) => d.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);

        // next spray: the evening before and on the day, unless that spray has already been recorded
        // visits booked for tomorrow are reminded the evening before, to the farmer and to the vet
        var isVet = await db.Tenants.IgnoreQueryFilters().AnyAsync(x => x.Id == t && x.Kind == TenantKind.Vet, ct);
        if (now.Hour >= 17) await VisitRemindersAsync(t, isVet, today.AddDays(1), Add, ct);
        await CareRemindersAsync(t, isVet, today, now.Hour, Add, ct);
        if (isVet)
        {
            if (now.Hour >= 20) await VetDayAsync(t, today, Add, ct);
            await db.SaveChangesAsync(ct);
            return; // the rest is about farms
        }

        if (await db.Tenants.IgnoreQueryFilters().AnyAsync(x => x.Id == t && x.Kind == TenantKind.Dairy, ct)) { await db.SaveChangesAsync(ct); return; } // a dairy has no crops to remind about

        var sprays = await Own<SprayRecord>(t).Include(s => s.Crop).ThenInclude(c => c!.CropMaster).Where(s => s.NextSprayDate != null).ToListAsync(ct);
        var done = await Own<SprayRecord>(t).Select(s => new { s.CropId, s.SprayDate }).ToListAsync(ct);
        foreach (var s in sprays)
        {
            var due = s.NextSprayDate!.Value.Date;
            if (done.Any(x => x.CropId == s.CropId && x.SprayDate.Date >= due)) continue;
            var body = S("Push.SprayBody", s.Crop?.CropMaster.Local() ?? "", D(due));
            if (due == today.AddDays(1) && now.Hour >= 17) Add($"spray:{s.Id}:{due:yyyyMMdd}:eve", S("Push.SprayTomorrow"), body);
            if (due == today && now.Hour >= 6) Add($"spray:{s.Id}:{due:yyyyMMdd}:day", S("Push.SprayToday"), body);
        }

        if (now.Hour >= 20)
        {
            var tomorrow = today.AddDays(1);
            var spent = (await Own<FinanceTransaction>(t).Where(x => x.Type == TransactionType.Expense && x.Date >= today && x.Date < tomorrow).Select(x => x.Amount).ToListAsync(ct)).Sum();
            if (spent > 0) Add($"day:{today:yyyyMMdd}", S("Push.DayTitle"), S("Push.DayBody", spent.ToString("N0", CultureInfo.CurrentCulture)), "info");
        }

        foreach (var i in await Own<InventoryItem>(t).Where(i => i.MinStock > 0 && i.StockQuantity <= i.MinStock).ToListAsync(ct))
            Add($"low:{i.Id}:{today:yyyy-MM}", S("Push.LowStock"), S("Push.LowStockBody", i.Name, i.StockQuantity.ToString("0.##"), i.MinStock.ToString("0.##")));
        foreach (var l in await Own<Loan>(t).Where(l => l.InstallmentsPaid < l.TenureMonths).ToListAsync(ct))
        {
            var due = l.StartDate.AddMonths(l.InstallmentsPaid + 1).Date;
            if ((due - today).TotalDays <= 3) Add($"emi:{l.Id}:{l.InstallmentsPaid}", S(due < today ? "Push.EmiOverdue" : "Push.EmiSoon"), S("Push.EmiBody", l.Lender, l.Emi.ToString("N0"), D(due)), due < today ? "danger" : "warning");
        }
        foreach (var p in await Own<InsurancePolicy>(t).ToListAsync(ct))
            if ((p.EndDate.Date - today).TotalDays is <= 30 and >= 0) Add($"ins:{p.Id}:{p.EndDate:yyyyMMdd}", S("Push.Insurance"), S("Push.InsuranceBody", p.PolicyNumber, D(p.EndDate)));
        foreach (var v in await Own<VetRecord>(t).Where(v => v.NextDue != null).ToListAsync(ct))
            if ((v.NextDue!.Value.Date - today).TotalDays is <= 3 and >= 0) Add($"vet:{v.Id}:{v.NextDue:yyyyMMdd}", S("Push.Vet"), S("Push.DueOn", D(v.NextDue.Value)));
        foreach (var x in await Own<LabTest>(t).Where(x => x.NextTestDate != null).ToListAsync(ct))
            if ((x.NextTestDate!.Value.Date - today).TotalDays is <= 3 and >= 0) Add($"lab:{x.Id}:{x.NextTestDate:yyyyMMdd}", S("Push.Lab"), S("Push.DueOn", D(x.NextTestDate.Value)));
        foreach (var f in (await Own<FinanceTransaction>(t).Where(x => x.Type == TransactionType.Expense && x.Amount > x.PaidAmount).ToListAsync(ct)).OrderBy(x => x.Date).Take(20))
            if ((today - f.Date).TotalDays >= 30) Add($"unpaid:{f.Id}:{today:yyyy-MM}", S("Push.Unpaid"), S("Push.UnpaidBody", (f.Amount - f.PaidAmount).ToString("N0"), D(f.Date)));

        // government schemes entered by the admin (never scraped or invented)
        var recent = DateTime.UtcNow.AddDays(-14);
        foreach (var g in await db.GovSchemes.IgnoreQueryFilters().AsNoTracking().Where(g => g.IsActive && !g.IsDeleted).ToListAsync(ct))
        {
            if (!string.IsNullOrWhiteSpace(g.District) && !string.Equals(g.District.Trim(), district?.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
            if (g.Deadline != null && g.Deadline.Value.Date < today) continue;
            if (g.CreatedAtUtc >= recent) Add($"scheme:{g.Id}:new", S("Push.SchemeNew"), g.Name, "info");
            if (g.Deadline != null && (g.Deadline.Value.Date - today).TotalDays <= 7) Add($"scheme:{g.Id}:deadline", S("Push.SchemeDeadline"), $"{g.Name} — {D(g.Deadline.Value)}");
        }

        if (fetchOnline && now.Hour >= 6) await WeatherAsync(t, today, Add, ct);
        if (fetchOnline && market.IsConfigured) await PricesAsync(t, today, Add, ct);
        await db.SaveChangesAsync(ct);
    }

    async Task VisitRemindersAsync(Guid t, bool isVet, DateTime day, Action<string, string, string, string> add, CancellationToken ct)
    {
        var next = day.AddDays(1);
        var visits = await db.VetVisits.IgnoreQueryFilters().AsNoTracking().Where(v => !v.IsDeleted && (isVet ? v.VetTenantId == t : v.TenantId == t)
            && v.PreferredDate >= day && v.PreferredDate < next && (v.Status == VisitStatus.Requested || v.Status == VisitStatus.Accepted)).ToListAsync(ct);
        foreach (var v in visits)
        {
            var who = isVet ? $"{v.FarmerName}, {v.Village} · {v.FarmerPhone}" : v.VetName;
            var waiting = v.Status == VisitStatus.Requested ? $" · {L["Push.VisitPending"].Value}" : "";
            add($"visitday:{v.Id}:{day:yyyyMMdd}", L[isVet ? "Push.VisitTomorrowVet" : "Push.VisitTomorrow"].Value, $"{who} · {L.E(v.Animal)} · {v.Problem} · {day:dd-MM-yyyy}{waiting}", "warning");
        }
    }

    async Task CareRemindersAsync(Guid t, bool isVet, DateTime today, int hour, Action<string, string, string, string> add, CancellationToken ct)
    {
        if (hour < 6) return;
        static string D(DateTime d) => d.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
        var soon = today.AddDays(7).AddDays(1); var tomorrow = today.AddDays(1);

        // next check-up or vaccination: the evening before and on the day
        var follow = await db.VetFollowUps.IgnoreQueryFilters().AsNoTracking().Where(x => !x.IsDeleted && !x.Done && (isVet ? x.TenantId == t : x.FarmerTenantId == t) && x.Date >= today && x.Date < soon).ToListAsync(ct);
        foreach (var x in follow.Where(x => x.Date == today || (x.Date == tomorrow && hour >= 17)))
            add($"follow:{x.Id}:{(x.Date == today ? "day" : "eve")}", L[x.Date == today ? "Vc.FollowToday" : "Vc.FollowTomorrow"].Value, $"{(isVet ? x.FarmerName + ", " + x.Village + " · " : "")}{L.E(x.Animal)} {x.AnimalTag} · {x.Purpose} · {D(x.Date)}", "warning");

        // pregnancy check and calving, announced a week ahead
        var ai = await db.VetInseminations.IgnoreQueryFilters().AsNoTracking().Where(x => !x.IsDeleted && (isVet ? x.TenantId == t : x.FarmerTenantId == t) && (x.Result == InseminationOutcome.Waiting || x.Result == InseminationOutcome.Pregnant)).ToListAsync(ct);
        foreach (var x in ai)
        {
            var due = x.Result == InseminationOutcome.Waiting ? x.CheckDate : x.ExpectedCalving;
            if (due < today || due >= soon) continue;
            add($"ai:{x.Id}:{x.Result}", L[x.Result == InseminationOutcome.Waiting ? "Vc.CheckDue" : "Vc.CalvingDue"].Value, $"{(isVet ? x.FarmerName + ", " + x.Village + " · " : "")}{L.E(x.Animal)} {x.AnimalTag} · {D(due)}", "warning");
        }
        if (!isVet) return;

        var mins = await Own<VetStockAlert>(t).ToListAsync(ct);
        var ids = mins.Select(a => a.MedicineId).ToList();
        var meds = await Own<VetMedicine>(t).Where(m => ids.Contains(m.Id)).ToListAsync(ct);
        foreach (var m in meds.Where(m => m.Stock <= mins.First(a => a.MedicineId == m.Id).MinStock))
            add($"stock:{m.Id}:{today:yyyy-MM}", L["Push.LowStock"].Value, $"{m.Name}: {m.Stock:0.##}", "warning");
        var limit = today.AddDays(31);
        foreach (var x in await Own<VetExpiry>(t).Where(x => !x.Cleared && x.ExpiryDate < limit).ToListAsync(ct))
            add($"expiry:{x.Id}", L["Vc.ExpirySoon"].Value, $"{x.MedicineName} · {D(x.ExpiryDate)}", "danger");
    }

    async Task VetDayAsync(Guid t, DateTime today, Action<string, string, string, string> add, CancellationToken ct)
    {
        var next = today.AddDays(1);
        var bills = await Own<VetCase>(t).Where(c => c.Date >= today && c.Date < next).Select(c => new { c.Total, c.Paid }).ToListAsync(ct);
        if (bills.Count == 0) return;
        decimal total = bills.Sum(b => b.Total), paid = bills.Sum(b => b.Paid);
        add($"day:{today:yyyyMMdd}", L["Push.VetDayTitle"].Value, string.Format(CultureInfo.CurrentCulture, L["Push.VetDayBody"].Value, bills.Count, total.ToString("N0"), paid.ToString("N0"), (total - paid).ToString("N0")), "info");
    }

    async Task WeatherAsync(Guid t, DateTime today, Action<string, string, string, string> add, CancellationToken ct)
    {
        var farm = await Own<Farm>(t).FirstOrDefaultAsync(f => f.Latitude != null && f.Longitude != null, ct);
        if (farm == null || !await plans.HasFeatureAsync(t, "Weather")) return;
        var r = await weather.GetAsync(farm.Latitude!.Value, farm.Longitude!.Value, ct);
        if (!r.Ok) return; // no forecast, no message
        foreach (var a in WeatherAdvisor.Evaluate(r.Days).Where(a => a.Level != "ok"))
            add($"wx:{today:yyyyMMdd}:{a.Activity}", $"{farm.Name}: {L[a.Activity]}", L[a.Level == "skip" ? "Rain forecast, consider postponing irrigation." : a.Message], a.Level is "avoid" or "alert" ? "danger" : "warning");
    }

    async Task PricesAsync(Guid t, DateTime today, Action<string, string, string, string> add, CancellationToken ct)
    {
        foreach (var a in await db.TargetAlerts.IgnoreQueryFilters().Where(a => a.TenantId == t && !a.IsDeleted && !a.Triggered).ToListAsync(ct))
        {
            var r = await market.GetAsync(a.Commodity, "Maharashtra", ct);
            if (!r.Ok || r.Rows.Count == 0) continue;
            var row = a.Above ? r.Rows.MaxBy(x => x.ModalPrice)! : r.Rows.MinBy(x => x.ModalPrice)!;
            if (a.Above ? row.ModalPrice < a.TargetPrice : row.ModalPrice > a.TargetPrice) continue;
            a.Triggered = true;
            add($"price:{a.Id}:{today:yyyyMMdd}", $"{L["Push.Price"]}: {a.Commodity}", $"{row.Market}: ₹{row.ModalPrice:N0} / {L["quintal"]} ({row.Date:dd-MM-yyyy})", "info");
        }
    }
}
