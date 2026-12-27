using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Services;

/// <summary>One member's account for a period. Balance above zero: the dairy owes the member.</summary>
public record DairyStatement(DairyMember Member, DateTime From, DateTime To, decimal Opening, List<DairyCollection> Milk, List<DairyAdjustment> Adjustments, List<DairyPayment> Payments)
{
    public decimal Litres => Milk.Sum(m => m.Litres);
    public decimal MilkAmount => Milk.Sum(m => m.Amount);
    public decimal Bonus => Adjustments.Where(a => a.Kind == DairyAdjustKind.Bonus).Sum(a => a.Amount);
    public decimal Cuts => Adjustments.Where(a => a.Kind != DairyAdjustKind.Bonus).Sum(a => a.Amount);
    public decimal Paid => Payments.Sum(p => p.Amount);
    public decimal Closing => Opening + MilkAmount + Bonus - Cuts - Paid;
}

public enum DairyLineType { Milk = 1, Advance, Feed, Deduction, Bonus, Payment }

/// <summary>One thing that happened on a member's account. Effect is what it did to the balance; a removed line did nothing.</summary>
public record DairyLine(DateTime Date, DateTime EnteredUtc, DairyLineType Type, string Dairy, decimal Effect, DateTime? RemovedUtc)
{
    public DairyCollection? Milk { get; init; }
    public string? Item { get; init; }
    public decimal Quantity { get; init; }
    public string? Unit { get; init; }
    public string? Note { get; init; }
    public string? Mode { get; init; }
    public decimal Balance { get; init; }
}

public record DairyAlert(DairyMember Member, DateTime Date, string Key, decimal Was, decimal Now);

public static class DairyMath
{
    /// <summary>What to hand over for a bill. With an installment, only that much of an old advance is held back.</summary>
    public static decimal Suggested(DairyStatement s)
    {
        var advances = s.Adjustments.Where(a => a.Kind == DairyAdjustKind.Advance).Sum(a => a.Amount);
        var earned = s.MilkAmount + s.Bonus - (s.Cuts - advances) - s.Paid;
        var debt = earned - s.Closing;
        return s.Member.Installment > 0 && debt > 0 ? Math.Max(0, earned - Math.Min(s.Member.Installment, debt)) : Math.Max(0, s.Closing);
    }

    /// <summary>A member whose latest milk is clearly thinner or much less than their own recent average.</summary>
    public static List<DairyAlert> Alerts(IEnumerable<DairyMember> members, IEnumerable<DairyCollection> recent, DateTime today)
    {
        var who = members.ToDictionary(m => m.Id); var list = new List<DairyAlert>();
        foreach (var g in recent.GroupBy(c => (c.MemberId, c.Shift, c.MilkType)))
        {
            var ordered = g.OrderByDescending(c => c.Date).ToList(); var last = ordered[0]; var before = ordered.Skip(1).Take(10).ToList();
            if (before.Count < 3 || last.Date < today.AddDays(-1) || !who.TryGetValue(last.MemberId, out var m)) continue;
            decimal fat = before.Average(c => c.Fat), snf = before.Average(c => c.Snf), litres = before.Average(c => c.Litres);
            if (fat - last.Fat >= 0.5m) list.Add(new(m, last.Date, "Dy.LowFat", Math.Round(fat, 1), last.Fat));
            if (snf - last.Snf >= 0.4m) list.Add(new(m, last.Date, "Dy.LowSnf", Math.Round(snf, 1), last.Snf));
            if (last.Litres <= litres * 0.7m) list.Add(new(m, last.Date, "Dy.LessMilk", Math.Round(litres, 1), last.Litres));
        }
        return list.OrderByDescending(a => a.Date).ThenBy(a => a.Member.Code).ToList();
    }

    /// <summary>Every entry in date order with the balance after it. Removed entries stay listed, so nothing vanishes unnoticed.</summary>
    public static List<DairyLine> History(string dairy, IEnumerable<DairyCollection> milk, IEnumerable<DairyAdjustment> adj, IEnumerable<DairyPayment> pay, IReadOnlyDictionary<Guid, DairyStock> stock)
    {
        static DateTime? Gone(BaseEntity e) => e.IsDeleted ? e.DeletedAtUtc ?? e.UpdatedAtUtc ?? e.CreatedAtUtc : null;
        var lines = milk.Select(c => new DairyLine(c.Date, c.CreatedAtUtc, DairyLineType.Milk, dairy, c.Amount, Gone(c)) { Milk = c })
            .Concat(adj.Select(a =>
            {
                var item = a.StockId is { } id ? stock.GetValueOrDefault(id) : null;
                var type = a.Kind switch { DairyAdjustKind.Advance => DairyLineType.Advance, DairyAdjustKind.Feed => DairyLineType.Feed, DairyAdjustKind.Bonus => DairyLineType.Bonus, _ => DairyLineType.Deduction };
                return new DairyLine(a.Date, a.CreatedAtUtc, type, dairy, a.Kind == DairyAdjustKind.Bonus ? a.Amount : -a.Amount, Gone(a)) { Item = item?.Name, Unit = item?.Unit, Quantity = a.Quantity, Note = a.Note == item?.Name ? null : a.Note };
            }))
            .Concat(pay.Select(p => new DairyLine(p.Date, p.CreatedAtUtc, DairyLineType.Payment, dairy, -p.Amount, Gone(p)) { Mode = p.Mode, Note = p.Note }))
            .OrderBy(l => l.Date).ThenBy(l => l.EnteredUtc);
        decimal balance = 0;
        return lines.Select(l => l with { Balance = l.RemovedUtc == null ? balance += l.Effect : balance }).ToList();
    }

    public static decimal Rate(DairyRate r, decimal fat, decimal snf) =>
        Math.Max(0, Math.Round(r.BaseRate + (fat - r.BaseFat) * 10 * r.FatStep + (snf - r.BaseSnf) * 10 * r.SnfStep, 2, MidpointRounding.AwayFromZero));

    /// <summary>The payment cycle holding a day. A 10-day cycle is 1-10, 11-20 and 21 to month end; the last one takes the leftover days.</summary>
    public static (DateTime From, DateTime To) Cycle(DateTime day, int days)
    {
        days = Math.Clamp(days, 1, 31);
        var blocks = Math.Max(1, 30 / days);
        var i = Math.Min((day.Day - 1) / days, blocks - 1);
        var from = new DateTime(day.Year, day.Month, i * days + 1);
        var to = i == blocks - 1 ? new DateTime(day.Year, day.Month, DateTime.DaysInMonth(day.Year, day.Month)) : from.AddDays(days - 1);
        return (from, to);
    }

    public static DairyStatement Statement(DairyMember m, DateTime from, DateTime to, IReadOnlyCollection<DairyCollection> milk, IReadOnlyCollection<DairyAdjustment> adj, IReadOnlyCollection<DairyPayment> pay)
    {
        var opening = milk.Where(x => x.Date < from).Sum(x => x.Amount)
            + adj.Where(x => x.Date < from).Sum(x => x.Kind == DairyAdjustKind.Bonus ? x.Amount : -x.Amount)
            - pay.Where(x => x.Date < from).Sum(x => x.Amount);
        bool In(DateTime d) => d >= from && d <= to;
        return new(m, from, to, opening, milk.Where(x => In(x.Date)).OrderBy(x => x.Date).ThenBy(x => x.Shift).ToList(),
            adj.Where(x => In(x.Date)).OrderBy(x => x.Date).ToList(), pay.Where(x => In(x.Date)).OrderBy(x => x.Date).ToList());
    }
}

/// <summary>A farmer's own milk across every dairy that has their mobile number. This is the only place dairy rows are read
/// across accounts, and it returns nothing but the signed-in farmer's own member records.</summary>
public class DairyFarmerService(AppDbContext db, VetLedger ledger)
{
    IQueryable<T> All<T>() where T : TenantEntity => db.Set<T>().IgnoreQueryFilters().AsNoTracking().Where(x => !x.IsDeleted);

    /// <summary>Dairy entries under this farmer's number that still wait for the dairy's code.</summary>
    public async Task<int> WaitingAsync(Guid farmer)
    {
        var phone = await ledger.OwnPhoneAsync(farmer);
        return phone == "" ? 0 : await All<DairyMember>().CountAsync(m => m.Phone == phone && m.LinkedTenantId == null);
    }

    public async Task<bool> LinkAsync(Guid farmer, string code)
    {
        var phone = await ledger.OwnPhoneAsync(farmer);
        if (phone == "" || code.Length != 6) return false;
        var found = await db.DairyMembers.IgnoreQueryFilters().Where(m => !m.IsDeleted && m.Phone == phone && m.LinkedTenantId == null && m.LinkCode == code).ToListAsync();
        foreach (var m in found) m.LinkedTenantId = farmer;
        await db.SaveChangesAsync();
        return found.Count > 0;
    }

    public async Task<List<(DairyMember Member, string Dairy, string? DairyPhone, int CycleDays)>> MembershipsAsync(Guid farmer)
    {
        var members = await All<DairyMember>().Where(m => m.LinkedTenantId == farmer).ToListAsync();
        var ids = members.Select(m => m.TenantId).ToList();
        var profiles = await All<DairyProfile>().Where(p => ids.Contains(p.TenantId)).ToListAsync();
        var names = await db.Tenants.IgnoreQueryFilters().AsNoTracking().Where(t => ids.Contains(t.Id) && !t.IsDeleted).Select(t => new { t.Id, t.Name }).ToListAsync();
        return members.Where(m => names.Any(n => n.Id == m.TenantId)).Select(m =>
        {
            var p = profiles.FirstOrDefault(x => x.TenantId == m.TenantId);
            return (m, p?.Name ?? names.First(n => n.Id == m.TenantId).Name, p?.Phone, p?.CycleDays ?? 10);
        }).OrderBy(x => x.Item2).ToList();
    }

    /// <summary>The whole account at one dairy. Call only with a member record that MembershipsAsync returned.</summary>
    public async Task<List<DairyLine>> HistoryAsync(DairyMember m, string dairy)
    {
        IQueryable<T> Any<T>() where T : TenantEntity => db.Set<T>().IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == m.TenantId);
        return DairyMath.History(dairy,
            await Any<DairyCollection>().Where(x => x.MemberId == m.Id).ToListAsync(),
            await Any<DairyAdjustment>().Where(x => x.MemberId == m.Id).ToListAsync(),
            await Any<DairyPayment>().Where(x => x.MemberId == m.Id).ToListAsync(),
            await Any<DairyStock>().ToDictionaryAsync(x => x.Id));
    }

    public async Task<List<DairyRequest>> RequestsAsync(DairyMember m) =>
        (await All<DairyRequest>().Where(x => x.TenantId == m.TenantId && x.MemberId == m.Id).ToListAsync()).OrderByDescending(x => x.CreatedAtUtc).ToList();

    public async Task<List<DairyRate>> RatesAsync(Guid dairy, DateTime on) =>
        (await All<DairyRate>().Where(r => r.TenantId == dairy && r.EffectiveFrom <= on).ToListAsync()).GroupBy(r => r.MilkType).Select(g => g.OrderByDescending(r => r.EffectiveFrom).ThenByDescending(r => r.CreatedAtUtc).First()).OrderBy(r => r.MilkType).ToList();

    public async Task<DairyStatement> StatementAsync(DairyMember m, DateTime from, DateTime to) => DairyMath.Statement(m, from, to,
        await All<DairyCollection>().Where(x => x.TenantId == m.TenantId && x.MemberId == m.Id).ToListAsync(),
        await All<DairyAdjustment>().Where(x => x.TenantId == m.TenantId && x.MemberId == m.Id).ToListAsync(),
        await All<DairyPayment>().Where(x => x.TenantId == m.TenantId && x.MemberId == m.Id).ToListAsync());
}
