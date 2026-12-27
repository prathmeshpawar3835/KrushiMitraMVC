using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public class DairyMemberVm
{
    public Guid? Id { get; set; }
    [Required, StringLength(80)] public string Name { get; set; } = "";
    [StringLength(20)] public string? Phone { get; set; }
    [StringLength(80)] public string? Village { get; set; }
    public MilkType MilkType { get; set; } = MilkType.Cow;
    [StringLength(60)] public string? UpiId { get; set; }
    [StringLength(120)] public string? BankDetails { get; set; }
    [Range(0, 1000000)] public decimal Installment { get; set; }
    public bool IsActive { get; set; } = true;
}

public class DairyCustomerVm
{
    public Guid? Id { get; set; }
    [Required, StringLength(80)] public string Name { get; set; } = "";
    [StringLength(20)] public string? Phone { get; set; }
    [StringLength(160)] public string? Address { get; set; }
    [Range(0, 1000)] public decimal DailyLitres { get; set; }
    [Range(0, 1000)] public decimal RatePerLitre { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>What the history page shows: the chosen lines, newest first, and totals over the same dates (removed lines excluded).</summary>
public record DairyHistory(List<DairyLine> Lines, Dictionary<DairyLineType, decimal> Totals, decimal Litres, decimal Balance, DateTime? From, DateTime? To, DairyLineType? Type, Guid? Member, string Title)
{
    public static DairyHistory Of(IEnumerable<DairyLine> all, DateTime? from, DateTime? to, DairyLineType? type, Guid? member, string title)
    {
        var list = all.ToList();
        var balance = list.Where(l => l.RemovedUtc == null).Sum(l => l.Effect);
        var period = list.Where(l => (from == null || l.Date >= from) && (to == null || l.Date <= to)).ToList();
        var live = period.Where(l => l.RemovedUtc == null).ToList();
        return new(period.Where(l => type == null || l.Type == type).OrderByDescending(l => l.Date).ThenByDescending(l => l.EnteredUtc).ToList(),
            Enum.GetValues<DairyLineType>().ToDictionary(t => t, t => live.Where(l => l.Type == t).Sum(l => Math.Abs(l.Effect))),
            live.Sum(l => l.Milk?.Litres ?? 0), balance, from, to, type, member, title);
    }

    public byte[] Csv()
    {
        static string N(decimal d) => d.ToString("0.##", CultureInfo.InvariantCulture);
        var csv = new StringBuilder("Date,Dairy,Type,Litres,Fat,SNF,Rate,Item,Quantity,Note,Amount,Balance,Removed\r\n");
        foreach (var l in Lines) csv.Append(string.Join(",", l.Date.ToString("yyyy-MM-dd"), DairyRules.Cell(l.Dairy), l.Type, l.Milk == null ? "" : N(l.Milk.Litres), l.Milk == null ? "" : N(l.Milk.Fat), l.Milk == null ? "" : N(l.Milk.Snf), l.Milk == null ? "" : N(l.Milk.Rate),
            DairyRules.Cell(l.Item), l.Quantity > 0 ? N(l.Quantity) : "", DairyRules.Cell(l.Note ?? l.Mode), N(l.Effect), N(l.Balance), l.RemovedUtc == null ? "" : "yes")).Append("\r\n");
        return DairyRules.Utf8(csv);
    }
}

public record AnimalProfit(Animal Animal, decimal Litres, decimal Income, decimal Feed, decimal Care);
public record DairyRequestRow(DairyRequest Request, DairyMember? Member);
public record DairyDay(DateTime Date, decimal Litres, decimal Amount);
public record DairyDash(List<DairyCollection> Today, List<DairyDay> Days, int Members, decimal ToPay, decimal ToReceive, decimal CustomerToday, List<DairyStock> LowStock, bool NeedsRate, List<DairyAlert> Alerts);
public record DairyMemberRow(DairyMember Member, decimal Balance, bool Registered);
public record DairyCustomerRow(DairyCustomer Customer, decimal Balance, DairyDelivery? Today);
public record DairyReport(DateTime From, DateTime To, List<DairyStatement> Bills, List<(DateTime Date, decimal Morning, decimal Evening, decimal Fat, decimal Amount)> Days, decimal MilkCost, decimal UnionSales, decimal OtherSales, decimal CustomerSales, decimal UnionLitres, decimal CustomerLitres, decimal Expenses, DateTime? LockedUpto);

public static class DairyRules
{
    public static DateTime Today => IndiaTime.Now.Date;
    public static bool BadDate(DateTime d) => d > Today || d < Today.AddYears(-2);
    public static string NewLinkCode() => System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
    public static async Task<bool> LockedAsync(AppDbContext db, DateTime date) => await db.DairyProfiles.AnyAsync(p => p.LockedUpto != null && date <= p.LockedUpto);
    public static async Task<string> NameAsync(AppDbContext db, Guid tenant) =>
        (await db.DairyProfiles.AsNoTracking().Select(p => p.Name).FirstOrDefaultAsync())
        ?? await db.Tenants.IgnoreQueryFilters().Where(t => t.Id == tenant).Select(t => t.Name).FirstAsync();

    // a leading =, +, - or @ would be run as a formula by a spreadsheet
    public static string Cell(string? s) => "\"" + (s is { Length: > 0 } && "=+-@".Contains(s[0]) ? "'" + s : s ?? "").Replace("\"", "\"\"") + "\"";
    public static byte[] Utf8(StringBuilder csv) => Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
}

/// <summary>The collection counter: open to the dairy owner and to collection staff. It shows no money owed and changes no rates.</summary>
[Authorize, HasPermission(Modules2.Dairy, "Add"), Route("Dairy")]
public class DairyDeskController(AppDbContext db, ICurrentUser me, VisitNotifier notify, Microsoft.Extensions.Localization.IStringLocalizer<KrushiMitra.Web.SharedResource> L) : Controller
{
    static DateTime Today => DairyRules.Today;

    [HttpGet("Collect")]
    public async Task<IActionResult> Collect(DateTime? date, MilkShift? shift)
    {
        var on = date?.Date ?? Today;
        var sh = shift ?? (IndiaTime.Now.Hour < 14 ? MilkShift.Morning : MilkShift.Evening);
        ViewBag.Date = on; ViewBag.Shift = sh; ViewBag.Owner = me.TenantId;
        ViewBag.Members = await db.DairyMembers.AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Code).ToListAsync();
        ViewBag.Rates = (await db.DairyRates.AsNoTracking().Where(r => r.EffectiveFrom <= on).ToListAsync()).GroupBy(r => r.MilkType).Select(g => g.OrderByDescending(r => r.EffectiveFrom).ThenByDescending(r => r.CreatedAtUtc).First()).ToList();
        var since = on.AddDays(-15);
        ViewBag.Last = (await db.DairyCollections.AsNoTracking().Where(c => c.Date >= since && c.Date <= on).ToListAsync()).GroupBy(c => c.MemberId).ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.Date).ThenByDescending(c => c.Shift).First());
        return View("~/Views/Dairy/Collect.cshtml", (await db.DairyCollections.AsNoTracking().Where(c => c.Date == on && c.Shift == sh).ToListAsync()).OrderByDescending(c => c.CreatedAtUtc).ToList());
    }

    /// <summary>Also takes entries queued while offline (header X-Offline), which want a plain answer instead of a page.</summary>
    [HttpPost("Collect")]
    public async Task<IActionResult> Collect(int code, DateTime date, MilkShift shift, MilkType? milkType, decimal litres, decimal fat, decimal snf)
    {
        var offline = Request.Headers.ContainsKey("X-Offline");
        var values = new { date = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), shift };
        IActionResult Fail(string key)
        {
            if (offline) return Json(new { ok = false, code = key, error = L[key].Value });
            TempData["Err"] = key; return RedirectToAction(nameof(Collect), values);
        }
        var member = await db.DairyMembers.FirstOrDefaultAsync(m => m.Code == code && m.IsActive);
        if (member == null) return Fail("Dy.NoMember");
        var type = milkType is { } t && Enum.IsDefined(t) ? t : member.MilkType;
        date = date.Date;
        if (DairyRules.BadDate(date) || !Enum.IsDefined(shift) || litres <= 0 || litres > 2000 || fat <= 0 || fat > 15 || snf < 0 || snf > 15) return Fail("Dy.BadEntry");
        if (await DairyRules.LockedAsync(db, date)) return Fail("Dy.Locked");
        litres = Math.Round(litres, 2); fat = Math.Round(fat, 2); snf = Math.Round(snf, 2);
        var rate = (await db.DairyRates.AsNoTracking().Where(r => r.MilkType == type && r.EffectiveFrom <= date).ToListAsync()).OrderByDescending(r => r.EffectiveFrom).ThenByDescending(r => r.CreatedAtUtc).FirstOrDefault();
        if (rate == null) return Fail("Dy.NoRate");
        var same = await db.DairyCollections.AsNoTracking().FirstOrDefaultAsync(c => c.MemberId == member.Id && c.Date == date && c.Shift == shift && c.MilkType == type);
        // an offline entry that already arrived is not an error, unless the figures differ
        if (same != null) return offline && same.Litres == litres && same.Fat == fat && same.Snf == snf ? Json(new { ok = true }) : Fail("Dy.Already");
        var price = DairyMath.Rate(rate, fat, snf);
        var entry = new DairyCollection { MemberId = member.Id, Date = date, Shift = shift, MilkType = type, Litres = litres, Fat = fat, Snf = snf, Rate = price, Amount = Math.Round(litres * price, 2, MidpointRounding.AwayFromZero) };
        db.DairyCollections.Add(entry);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { return Fail("Dy.Already"); } // the button was pressed twice
        if (member.LinkedTenantId is { } farmer)
            await notify.NotifyAsync(farmer, $"act:milk:{entry.Id}", "Dy.NotifyMilk",
                $"{await DairyRules.NameAsync(db, me.TenantId)} · {date:dd-MM-yyyy} {(shift == MilkShift.Morning ? "☀" : "🌙")} · {entry.Litres:0.##} L · Fat {entry.Fat:0.0#} · SNF {entry.Snf:0.0#} · ₹{entry.Rate:0.##}/L = ₹{entry.Amount:0.##}");
        if (offline) return Json(new { ok = true });
        TempData["ok"] = "Common.Saved";
        return RedirectToAction(nameof(Collect), values);
    }

    /// <summary>A small slip for a receipt printer.</summary>
    [HttpGet("Receipt/{id:guid}")]
    public async Task<IActionResult> Receipt(Guid id)
    {
        var c = await db.DairyCollections.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id); if (c == null) return NotFound();
        ViewBag.Member = await db.DairyMembers.AsNoTracking().FirstOrDefaultAsync(m => m.Id == c.MemberId);
        ViewBag.Dairy = await DairyRules.NameAsync(db, me.TenantId);
        return View("~/Views/Dairy/Receipt.cshtml", c);
    }
}

/// <summary>The dairy owner's books. Every query here is limited to the signed-in dairy by the database filter.</summary>
[Authorize, HasPermission(Modules2.Dairy, "Manage")]
public class DairyController(AppDbContext db, ICurrentUser me, VisitNotifier notify, UserManager<AppUser> users) : Controller
{
    static DateTime Today => DairyRules.Today;
    static bool BadDate(DateTime d) => DairyRules.BadDate(d);
    Task<bool> LockedAsync(DateTime d) => DairyRules.LockedAsync(db, d);
    Task<string> DairyNameAsync() => DairyRules.NameAsync(db, me.TenantId);
    static string Mode(string? mode) => mode is "Upi" or "Bank" ? mode : "Cash";
    static string? Short(string? note) => note?.Trim() is { Length: > 0 } n ? n[..Math.Min(n.Length, 200)] : null;
    /// <summary>Numbers typed with Marathi or Hindi numerals become ordinary digits.</summary>
    static string Digits(string? text) => string.Concat((text ?? "").Where(char.IsDigit).Select(c => (int)char.GetNumericValue(c)));

    IActionResult Back(string action, object? values = null, string? error = null)
    {
        if (error == null) TempData["ok"] = "Common.Saved"; else TempData["Err"] = error;
        return RedirectToAction(action, values);
    }

    async Task<int> CycleDaysAsync() => await db.DairyProfiles.Select(p => (int?)p.CycleDays).FirstOrDefaultAsync() ?? 10;

    /// <summary>A member who has linked their account hears about it at once; anyone else is simply skipped.</summary>
    async Task TellAsync(DairyMember m, string key, string titleKey, string body)
    {
        if (m.LinkedTenantId is { } farmer) await notify.NotifyAsync(farmer, key, titleKey, body);
    }

    async Task<List<DairyStatement>> StatementsAsync(DateTime from, DateTime to)
    {
        var members = await db.DairyMembers.AsNoTracking().OrderBy(m => m.Code).ToListAsync();
        var milk = (await db.DairyCollections.AsNoTracking().ToListAsync()).ToLookup(x => x.MemberId);
        var adj = (await db.DairyAdjustments.AsNoTracking().ToListAsync()).ToLookup(x => x.MemberId);
        var pay = (await db.DairyPayments.AsNoTracking().Where(p => p.MemberId != null).ToListAsync()).ToLookup(x => x.MemberId!.Value);
        return members.Select(m => DairyMath.Statement(m, from, to, milk[m.Id].ToList(), adj[m.Id].ToList(), pay[m.Id].ToList())).ToList();
    }

    // The database adds the money up, so years of entries are not read to show a balance. It adds as floating point
    // (SQLite cannot add decimals); amounts have two places, so rounding the total gives the exact figure.
    static decimal Money(double sum) => Math.Round((decimal)sum, 2);

    /// <summary>What each member is owed today: milk and bonus, less cuts and payments.</summary>
    async Task<Dictionary<Guid, decimal>> BalancesAsync(List<Guid>? only = null)
    {
        var today = Today;
        var milk = await db.DairyCollections.Where(x => x.Date <= today && (only == null || only.Contains(x.MemberId)))
            .GroupBy(x => x.MemberId).Select(g => new { g.Key, Sum = g.Sum(x => (double)x.Amount) }).ToListAsync();
        var adj = await db.DairyAdjustments.Where(x => x.Date <= today && (only == null || only.Contains(x.MemberId)))
            .GroupBy(x => new { x.MemberId, x.Kind }).Select(g => new { g.Key.MemberId, g.Key.Kind, Sum = g.Sum(x => (double)x.Amount) }).ToListAsync();
        var paid = await db.DairyPayments.Where(x => x.Date <= today && x.MemberId != null && (only == null || only.Contains(x.MemberId.Value)))
            .GroupBy(x => x.MemberId!.Value).Select(g => new { g.Key, Sum = g.Sum(x => (double)x.Amount) }).ToListAsync();
        var total = new Dictionary<Guid, decimal>();
        void Add(Guid id, decimal amount) => total[id] = total.GetValueOrDefault(id) + amount;
        foreach (var x in milk) Add(x.Key, Money(x.Sum));
        foreach (var x in adj) Add(x.MemberId, x.Kind == DairyAdjustKind.Bonus ? Money(x.Sum) : -Money(x.Sum));
        foreach (var x in paid) Add(x.Key, -Money(x.Sum));
        return total;
    }

    /// <summary>Rows for the given customers, or for all of them.</summary>
    async Task<List<DairyCustomerRow>> CustomerRowsAsync(List<DairyCustomer>? customers = null)
    {
        var only = customers?.Select(c => c.Id).ToList();
        customers ??= await db.DairyCustomers.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        var delivered = await db.DairyDeliveries.Where(d => only == null || only.Contains(d.CustomerId))
            .GroupBy(d => d.CustomerId).Select(g => new { g.Key, Sum = g.Sum(d => (double)d.Amount) }).ToDictionaryAsync(x => x.Key, x => x.Sum);
        var paid = await db.DairyPayments.Where(p => p.CustomerId != null && (only == null || only.Contains(p.CustomerId.Value)))
            .GroupBy(p => p.CustomerId!.Value).Select(g => new { g.Key, Sum = g.Sum(p => (double)p.Amount) }).ToDictionaryAsync(x => x.Key, x => x.Sum);
        var today = (await db.DairyDeliveries.AsNoTracking().Where(d => d.Date == Today && (only == null || only.Contains(d.CustomerId))).ToListAsync()).ToDictionary(d => d.CustomerId);
        return customers.Select(c => new DairyCustomerRow(c, Money(delivered.GetValueOrDefault(c.Id)) - Money(paid.GetValueOrDefault(c.Id)), today.GetValueOrDefault(c.Id))).ToList();
    }

    // ---- dashboard ----
    public async Task<IActionResult> Index()
    {
        var since = Today.AddDays(-13);
        var recent = await db.DairyCollections.AsNoTracking().Where(c => c.Date >= since).ToListAsync();
        var days = Enumerable.Range(0, 14).Select(i => since.AddDays(i)).Select(d => new DairyDay(d, recent.Where(c => c.Date == d).Sum(c => c.Litres), recent.Where(c => c.Date == d).Sum(c => c.Amount))).ToList();
        var members = await db.DairyMembers.AsNoTracking().OrderBy(m => m.Code).ToListAsync();
        var balances = await BalancesAsync();
        var stock = (await db.DairyStocks.AsNoTracking().ToListAsync()).Where(s => s.MinQuantity > 0 && s.Quantity <= s.MinQuantity).ToList();
        var customers = await CustomerRowsAsync();
        var from = Today.AddDays(-20);
        var alerts = DairyMath.Alerts(members, await db.DairyCollections.AsNoTracking().Where(c => c.Date >= from).ToListAsync(), Today);
        ViewBag.Pending = await db.DairyRequests.CountAsync(r => r.Status == DairyRequestStatus.Pending);
        return View(new DairyDash(recent.Where(c => c.Date == Today).ToList(), days, members.Count(m => m.IsActive), members.Sum(m => Math.Max(0, balances.GetValueOrDefault(m.Id))),
            customers.Sum(c => Math.Max(0, c.Balance)), customers.Sum(c => c.Today?.Litres ?? 0), stock, !await db.DairyRates.AnyAsync(), alerts));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCollection(Guid id)
    {
        var c = await db.DairyCollections.FirstOrDefaultAsync(x => x.Id == id); if (c == null) return NotFound();
        if (await LockedAsync(c.Date)) TempData["Err"] = "Dy.Locked";
        else { db.DairyCollections.Remove(c); await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; }
        return LocalRedirect($"/Dairy/Collect?date={c.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}&shift={c.Shift}");
    }

    // ---- members ----
    // removed rows are counted too, so an old number is never reused
    async Task<int> NextCodeAsync() => (await db.DairyMembers.IgnoreQueryFilters().Where(m => m.TenantId == me.TenantId).MaxAsync(m => (int?)m.Code) ?? 0) + 1;

    public async Task<IActionResult> Members(string? q)
    {
        var members = db.DairyMembers.AsNoTracking();
        if (q?.Trim() is { Length: > 0 } wanted)
        {
            var like = $"%{wanted}%"; var code = int.TryParse(wanted, out var n) ? n : -1;
            members = members.Where(m => EF.Functions.Like(m.Name, like) || m.Code == code || EF.Functions.Like(m.Phone!, like));
        }
        var page = await members.OrderBy(m => m.Code).PageAsync(HttpContext);
        var balances = await BalancesAsync(page.Select(m => m.Id).ToList());
        ViewBag.Q = q; ViewBag.NextCode = await NextCodeAsync(); ViewBag.Village = await db.DairyProfiles.Select(p => p.Village).FirstOrDefaultAsync();
        return View(new DbPage<DairyMemberRow>(page.Select(m => new DairyMemberRow(m, balances.GetValueOrDefault(m.Id), m.LinkedTenantId != null))));
    }

    [HttpPost]
    public async Task<IActionResult> SaveMember(DairyMemberVm m)
    {
        var phone = VetLedger.Last10(Digits(m.Phone));
        if (!ModelState.IsValid || !Enum.IsDefined(m.MilkType) || (!string.IsNullOrWhiteSpace(m.Phone) && phone == "")) return Back(nameof(Members), null, "Dy.BadEntry");
        var row = m.Id == null ? null : await db.DairyMembers.FirstOrDefaultAsync(x => x.Id == m.Id);
        if (m.Id != null && row == null) return NotFound();
        // the number is given once by the system: never typed, never changed, never handed to anyone else
        if (row == null) db.DairyMembers.Add(row = new DairyMember { Code = await NextCodeAsync(), LinkCode = DairyRules.NewLinkCode() });
        if (row.Phone != (phone == "" ? null : phone)) row.LinkedTenantId = null; // a new number must be linked again
        row.Name = m.Name.Trim(); row.Phone = phone == "" ? null : phone; row.Village = m.Village; row.MilkType = m.MilkType; row.UpiId = m.UpiId; row.BankDetails = m.BankDetails; row.Installment = m.Installment; row.IsActive = m.IsActive;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { return Back(nameof(Members), null, "Dy.BadEntry"); } // two members saved in the same instant
        return Back(nameof(Member), new { id = row.Id });
    }

    public async Task<IActionResult> Member(Guid id, DateTime? from, DateTime? to)
    {
        var m = await db.DairyMembers.FirstOrDefaultAsync(x => x.Id == id); if (m == null) return NotFound();
        if (m.LinkCode == "") { m.LinkCode = DairyRules.NewLinkCode(); await db.SaveChangesAsync(); }
        var cycle = DairyMath.Cycle(Today, await CycleDaysAsync());
        var f = from?.Date ?? cycle.From; var t = to?.Date ?? cycle.To;
        var statement = DairyMath.Statement(m, f, t,
            await db.DairyCollections.AsNoTracking().Where(x => x.MemberId == id).ToListAsync(),
            await db.DairyAdjustments.AsNoTracking().Where(x => x.MemberId == id).ToListAsync(),
            await db.DairyPayments.AsNoTracking().Where(x => x.MemberId == id).ToListAsync());
        ViewBag.Stock = await db.DairyStocks.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
        ViewBag.Dairy = await DairyNameAsync();
        ViewBag.Upi = m.UpiId == null ? null : UpiImage(m.UpiId, m.Name, DairyMath.Suggested(statement));
        return View(statement);
    }

    static string Qr(string text)
    {
        using var generator = new QRCoder.QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCoder.QRCodeGenerator.ECCLevel.M, forceUtf8: true);
        return "data:image/png;base64," + Convert.ToBase64String(new QRCoder.PngByteQRCode(data).GetGraphic(6));
    }

    static UpiPay? UpiImage(string id, string name, decimal amount)
    {
        if (amount <= 0 || !System.Text.RegularExpressions.Regex.IsMatch(id, Upi.IdPattern)) return null;
        var link = $"upi://pay?pa={id}&pn={Uri.EscapeDataString(name)}&am={amount.ToString("0.00", CultureInfo.InvariantCulture)}&cu=INR";
        return new UpiPay(id, amount, link, Qr(link));
    }

    [HttpPost]
    public async Task<IActionResult> NewCode(Guid id)
    {
        var m = await db.DairyMembers.FirstOrDefaultAsync(x => x.Id == id); if (m == null) return NotFound();
        if (m.LinkedTenantId != null) return Back(nameof(Member), new { id }); // a code the farmer has used stays theirs
        m.LinkCode = DairyRules.NewLinkCode(); await db.SaveChangesAsync();
        return Back(nameof(Member), new { id });
    }

    /// <summary>A card for the member: their number as a QR code for the counter, and the code that links their account.</summary>
    public async Task<IActionResult> Card(Guid id)
    {
        var m = await db.DairyMembers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id); if (m == null) return NotFound();
        ViewBag.Dairy = await DairyNameAsync(); ViewBag.Qr = Qr($"KM-DAIRY:{m.Code}");
        return View(m);
    }

    /// <summary>A member's whole history, the same lines the farmer sees.</summary>
    public async Task<IActionResult> History(Guid id, DateTime? from, DateTime? to, DairyLineType? type)
    {
        var m = await db.DairyMembers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id); if (m == null) return NotFound();
        // removed entries are included, so the filter that hides them is off and this dairy is named explicitly
        IQueryable<T> Any<T>() where T : TenantEntity => db.Set<T>().IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == me.TenantId);
        var lines = DairyMath.History(await DairyNameAsync(),
            await Any<DairyCollection>().Where(x => x.MemberId == id).ToListAsync(), await Any<DairyAdjustment>().Where(x => x.MemberId == id).ToListAsync(),
            await Any<DairyPayment>().Where(x => x.MemberId == id).ToListAsync(), await Any<DairyStock>().ToDictionaryAsync(x => x.Id));
        return View(DairyHistory.Of(lines, from, to, type, id, $"{m.Code} · {m.Name}"));
    }

    // ---- what members ask for ----
    public async Task<IActionResult> Requests()
    {
        var members = await db.DairyMembers.AsNoTracking().ToDictionaryAsync(m => m.Id);
        var rows = await db.DairyRequests.AsNoTracking().OrderBy(r => r.Status == DairyRequestStatus.Pending ? 0 : 1).ThenByDescending(r => r.CreatedAtUtc).PageAsync(HttpContext);
        return View(new DbPage<DairyRequestRow>(rows.Select(r => new DairyRequestRow(r, members.GetValueOrDefault(r.MemberId)))));
    }

    [HttpPost]
    public async Task<IActionResult> Answer(Guid id, bool accept, decimal amount, string? reply)
    {
        var r = await db.DairyRequests.FirstOrDefaultAsync(x => x.Id == id); if (r == null) return NotFound();
        if (r.Status != DairyRequestStatus.Pending) return Back(nameof(Requests), null, "Dy.Answered");
        var m = await db.DairyMembers.FirstOrDefaultAsync(x => x.Id == r.MemberId); if (m == null) return NotFound();
        if (amount < 0 || amount > 10_000_000) return Back(nameof(Requests), null, "Khata.BadAmount");
        r.Status = accept ? DairyRequestStatus.Accepted : DairyRequestStatus.Rejected; r.Reply = Short(reply); r.RepliedAtUtc = DateTime.UtcNow;
        // an accepted advance goes straight into the member's account; feed is entered on the member page with its stock item
        var advance = accept && r.Kind == DairyRequestKind.Advance && amount > 0;
        if (advance && await LockedAsync(Today)) return Back(nameof(Requests), null, "Dy.Locked");
        if (advance) db.DairyAdjustments.Add(new DairyAdjustment { MemberId = m.Id, Kind = DairyAdjustKind.Advance, Amount = Math.Round(amount, 2), Date = Today, Note = Short(r.Message) });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return Back(nameof(Requests), null, "Dy.Answered"); }
        await TellAsync(m, $"act:dans:{r.Id}", accept ? "Dy.NotifyAccepted" : "Dy.NotifyRejected", $"{await DairyNameAsync()} · {(advance ? $"₹{amount:0.##} · " : "")}{r.Reply ?? r.Message}");
        return Back(nameof(Requests));
    }

    [HttpPost]
    public async Task<IActionResult> Adjust(Guid memberId, DairyAdjustKind kind, decimal amount, DateTime? date, Guid? stockId, decimal quantity, string? note, bool fromStock = false)
    {
        IActionResult Done(string? error = null) => fromStock ? Back(nameof(Stock), null, error) : Back(nameof(Member), new { id = memberId }, error);
        var m = await db.DairyMembers.FirstOrDefaultAsync(x => x.Id == memberId); if (m == null) return NotFound();
        var on = date?.Date ?? Today;
        var stock = kind == DairyAdjustKind.Feed && stockId != null ? await db.DairyStocks.FirstOrDefaultAsync(s => s.Id == stockId) : null;
        if (amount == 0 && stock != null) amount = Math.Round(stock.Price * quantity, 2);
        if (!Enum.IsDefined(kind) || BadDate(on) || amount <= 0 || amount > 10_000_000 || quantity < 0 || (fromStock && (stock == null || quantity <= 0))) return Done("Dy.BadEntry");
        if (await LockedAsync(on)) return Done("Dy.Locked");
        if (stock != null && quantity > stock.Quantity) return Done("Dy.NoStock");
        var a = new DairyAdjustment { MemberId = memberId, Kind = kind, Amount = Math.Round(amount, 2), Date = on, StockId = stock?.Id, Quantity = stock == null ? 0 : quantity, Note = Short(note ?? stock?.Name) };
        db.DairyAdjustments.Add(a);
        if (stock != null && quantity > 0) { stock.Quantity -= quantity; db.DairyStockMoves.Add(new DairyStockMove { StockId = stock.Id, Date = on, Quantity = -quantity, Note = $"{m.Code} {m.Name}" }); }
        await db.SaveChangesAsync();
        await TellAsync(m, $"act:adj:{a.Id}", "Dy.NotifyAccount", $"{await DairyNameAsync()} · {on:dd-MM-yyyy} · ₹{a.Amount:0.##} {a.Note}");
        return Done();
    }

    [HttpPost]
    public async Task<IActionResult> PayMember(Guid memberId, decimal amount, DateTime? date, string? mode, string? note)
    {
        var m = await db.DairyMembers.FirstOrDefaultAsync(x => x.Id == memberId); if (m == null) return NotFound();
        var on = date?.Date ?? Today;
        if (BadDate(on) || amount <= 0 || amount > 10_000_000) return Back(nameof(Member), new { id = memberId }, "Khata.BadAmount");
        if (await LockedAsync(on)) return Back(nameof(Member), new { id = memberId }, "Dy.Locked");
        var p = new DairyPayment { MemberId = memberId, Amount = Math.Round(amount, 2), Date = on, Mode = Mode(mode), Note = Short(note) };
        db.DairyPayments.Add(p); await db.SaveChangesAsync();
        await TellAsync(m, $"act:dpay:{p.Id}", "Dy.NotifyPaid", $"{await DairyNameAsync()} · {on:dd-MM-yyyy} · ₹{p.Amount:0.##} ({p.Mode})");
        return Back(nameof(Member), new { id = memberId });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteAdjustment(Guid id)
    {
        var a = await db.DairyAdjustments.FirstOrDefaultAsync(x => x.Id == id); if (a == null) return NotFound();
        if (await LockedAsync(a.Date)) return Back(nameof(Member), new { id = a.MemberId }, "Dy.Locked");
        if (a.StockId != null && a.Quantity > 0 && await db.DairyStocks.FirstOrDefaultAsync(s => s.Id == a.StockId) is { } stock)
        {
            stock.Quantity += a.Quantity; db.DairyStockMoves.Add(new DairyStockMove { StockId = stock.Id, Date = Today, Quantity = a.Quantity, Note = "↩" });
        }
        db.DairyAdjustments.Remove(a); await db.SaveChangesAsync();
        return Back(nameof(Member), new { id = a.MemberId });
    }

    [HttpPost]
    public async Task<IActionResult> DeletePayment(Guid id)
    {
        var p = await db.DairyPayments.FirstOrDefaultAsync(x => x.Id == id); if (p == null) return NotFound();
        if (p.MemberId != null && await LockedAsync(p.Date)) return Back(nameof(Member), new { id = p.MemberId }, "Dy.Locked");
        db.DairyPayments.Remove(p); await db.SaveChangesAsync();
        return p.MemberId != null ? Back(nameof(Member), new { id = p.MemberId }) : Back(nameof(Customer), new { id = p.CustomerId });
    }

    // ---- milk customers ----
    public async Task<IActionResult> Customers() => View(new DbPage<DairyCustomerRow>(await CustomerRowsAsync(await db.DairyCustomers.AsNoTracking().OrderBy(c => c.Name).PageAsync(HttpContext))));

    [HttpPost]
    public async Task<IActionResult> SaveCustomer(DairyCustomerVm m)
    {
        var phone = VetLedger.Last10(Digits(m.Phone));
        if (!ModelState.IsValid || (!string.IsNullOrWhiteSpace(m.Phone) && phone == "")) return Back(nameof(Customers), null, "Dy.BadEntry");
        var row = m.Id == null ? null : await db.DairyCustomers.FirstOrDefaultAsync(x => x.Id == m.Id);
        if (m.Id != null && row == null) return NotFound();
        if (row == null) db.DairyCustomers.Add(row = new DairyCustomer());
        row.Name = m.Name.Trim(); row.Phone = phone == "" ? null : phone; row.Address = m.Address; row.DailyLitres = m.DailyLitres; row.RatePerLitre = m.RatePerLitre; row.IsActive = m.IsActive;
        await db.SaveChangesAsync();
        return Back(nameof(Customer), new { id = row.Id });
    }

    /// <summary>One tap: today's regular quantity for every customer who has no entry yet. Holidays already entered are kept.</summary>
    [HttpPost]
    public async Task<IActionResult> DeliverToday()
    {
        var done = (await db.DairyDeliveries.Where(d => d.Date == Today).Select(d => d.CustomerId).ToListAsync()).ToHashSet();
        foreach (var c in await db.DairyCustomers.Where(c => c.IsActive && c.DailyLitres > 0).ToListAsync())
            if (!done.Contains(c.Id)) db.DairyDeliveries.Add(new DairyDelivery { CustomerId = c.Id, Date = Today, Litres = c.DailyLitres, Rate = c.RatePerLitre, Amount = Math.Round(c.DailyLitres * c.RatePerLitre, 2) });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { return Back(nameof(Customers), null, "Dy.Already"); }
        return Back(nameof(Customers));
    }

    [HttpPost]
    public async Task<IActionResult> Delivery(Guid customerId, DateTime? date, decimal litres)
    {
        var c = await db.DairyCustomers.FirstOrDefaultAsync(x => x.Id == customerId); if (c == null) return NotFound();
        var on = date?.Date ?? Today;
        if (BadDate(on) || litres < 0 || litres > 1000) return Back(nameof(Customer), new { id = customerId }, "Dy.BadEntry");
        var row = await db.DairyDeliveries.FirstOrDefaultAsync(d => d.CustomerId == customerId && d.Date == on);
        if (row == null) db.DairyDeliveries.Add(row = new DairyDelivery { CustomerId = customerId, Date = on, Rate = c.RatePerLitre });
        row.Litres = litres; row.Amount = Math.Round(litres * row.Rate, 2);
        await db.SaveChangesAsync();
        return Back(nameof(Customer), new { id = customerId });
    }

    public async Task<IActionResult> Customer(Guid id, string? month)
    {
        var c = await db.DairyCustomers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id); if (c == null) return NotFound();
        var start = DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : new DateTime(Today.Year, Today.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        var all = await db.DairyDeliveries.AsNoTracking().Where(x => x.CustomerId == id).ToListAsync();
        var paid = await db.DairyPayments.AsNoTracking().Where(x => x.CustomerId == id).ToListAsync();
        ViewBag.Month = start; ViewBag.Dairy = await DairyNameAsync();
        ViewBag.Deliveries = all.Where(x => x.Date >= start && x.Date <= end).OrderByDescending(x => x.Date).ToList();
        ViewBag.Payments = paid.OrderByDescending(x => x.Date).Take(20).ToList();
        ViewBag.Balance = all.Sum(x => x.Amount) - paid.Sum(x => x.Amount);
        return View(c);
    }

    [HttpPost]
    public async Task<IActionResult> CustomerPay(Guid customerId, decimal amount, DateTime? date, string? mode)
    {
        if (!await db.DairyCustomers.AnyAsync(x => x.Id == customerId)) return NotFound();
        var on = date?.Date ?? Today;
        if (BadDate(on) || amount <= 0 || amount > 10_000_000) return Back(nameof(Customer), new { id = customerId }, "Khata.BadAmount");
        db.DairyPayments.Add(new DairyPayment { CustomerId = customerId, Amount = Math.Round(amount, 2), Date = on, Mode = Mode(mode) });
        await db.SaveChangesAsync();
        return Back(nameof(Customer), new { id = customerId });
    }

    // ---- sales to the union and of products ----
    public async Task<IActionResult> Sales() => View(await db.DairySales.AsNoTracking().OrderByDescending(s => s.Date).ThenByDescending(s => s.CreatedAtUtc).PageAsync(HttpContext));

    [HttpPost]
    public async Task<IActionResult> AddSale(DairySaleKind kind, string? item, decimal quantity, decimal amount, DateTime? date)
    {
        var on = date?.Date ?? Today;
        if (!Enum.IsDefined(kind) || BadDate(on) || quantity < 0 || amount <= 0 || amount > 100_000_000) return Back(nameof(Sales), null, "Dy.BadEntry");
        db.DairySales.Add(new DairySale { Kind = kind, Item = Short(item) ?? "", Quantity = quantity, Amount = Math.Round(amount, 2), Date = on });
        await db.SaveChangesAsync();
        return Back(nameof(Sales));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteSale(Guid id)
    {
        var s = await db.DairySales.FirstOrDefaultAsync(x => x.Id == id); if (s == null) return NotFound();
        db.DairySales.Remove(s); await db.SaveChangesAsync();
        return Back(nameof(Sales));
    }

    // ---- running costs ----
    public async Task<IActionResult> Expenses() => View(await db.DairyExpenses.AsNoTracking().OrderByDescending(x => x.Date).ThenByDescending(x => x.CreatedAtUtc).PageAsync(HttpContext));

    [HttpPost]
    public async Task<IActionResult> AddExpense(DairyExpenseKind kind, decimal amount, DateTime? date, string? note)
    {
        var on = date?.Date ?? Today;
        if (!Enum.IsDefined(kind) || BadDate(on) || amount <= 0 || amount > 100_000_000) return Back(nameof(Expenses), null, "Dy.BadEntry");
        db.DairyExpenses.Add(new DairyExpense { Kind = kind, Amount = Math.Round(amount, 2), Date = on, Note = Short(note) });
        await db.SaveChangesAsync();
        return Back(nameof(Expenses));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteExpense(Guid id)
    {
        var x = await db.DairyExpenses.FirstOrDefaultAsync(e => e.Id == id); if (x == null) return NotFound();
        db.DairyExpenses.Remove(x); await db.SaveChangesAsync();
        return Back(nameof(Expenses));
    }

    // ---- feed and material stock ----
    public async Task<IActionResult> Stock()
    {
        ViewBag.Members = await db.DairyMembers.AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Code).ToListAsync();
        ViewBag.Moves = await db.DairyStockMoves.AsNoTracking().OrderByDescending(m => m.Date).ThenByDescending(m => m.CreatedAtUtc).PageAsync(HttpContext, "moves");
        return View(await db.DairyStocks.AsNoTracking().OrderBy(s => s.Name).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> SaveStock(string? name, string? unit, decimal quantity, decimal minQuantity, decimal price)
    {
        if (Short(name) is not { } n || quantity < 0 || minQuantity < 0 || price < 0) return Back(nameof(Stock), null, "Dy.BadEntry");
        var item = new DairyStock { Name = n, Unit = Short(unit) ?? "kg", Quantity = quantity, MinQuantity = minQuantity, Price = price };
        db.DairyStocks.Add(item);
        if (quantity > 0) db.DairyStockMoves.Add(new DairyStockMove { StockId = item.Id, Date = Today, Quantity = quantity });
        await db.SaveChangesAsync();
        return Back(nameof(Stock));
    }

    [HttpPost]
    public async Task<IActionResult> MoveStock(Guid id, decimal quantity, decimal? price, string? note, bool remove = false)
    {
        if (remove) quantity = -Math.Abs(quantity);
        var s = await db.DairyStocks.FirstOrDefaultAsync(x => x.Id == id); if (s == null) return NotFound();
        if (quantity == 0 || s.Quantity + quantity < 0 || price < 0) return Back(nameof(Stock), null, "Dy.NoStock");
        s.Quantity += quantity; if (price > 0) s.Price = price.Value;
        db.DairyStockMoves.Add(new DairyStockMove { StockId = id, Date = Today, Quantity = quantity, Note = Short(note) });
        await db.SaveChangesAsync();
        return Back(nameof(Stock));
    }

    // ---- rates ----
    public async Task<IActionResult> Rates() => View((await db.DairyRates.AsNoTracking().ToListAsync()).OrderByDescending(r => r.EffectiveFrom).ThenByDescending(r => r.CreatedAtUtc).ToList());

    [HttpPost]
    public async Task<IActionResult> AddRate(MilkType milkType, DateTime? effectiveFrom, decimal baseFat, decimal baseSnf, decimal baseRate, decimal fatStep, decimal snfStep)
    {
        if (!Enum.IsDefined(milkType) || baseFat <= 0 || baseFat > 15 || baseSnf <= 0 || baseSnf > 15 || baseRate <= 0 || baseRate > 500 || fatStep < 0 || fatStep > 20 || snfStep < 0 || snfStep > 20)
            return Back(nameof(Rates), null, "Dy.BadEntry");
        db.DairyRates.Add(new DairyRate { MilkType = milkType, EffectiveFrom = effectiveFrom?.Date ?? Today, BaseFat = baseFat, BaseSnf = baseSnf, BaseRate = baseRate, FatStep = fatStep, SnfStep = snfStep });
        await db.SaveChangesAsync();
        return Back(nameof(Rates));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteRate(Guid id)
    {
        var r = await db.DairyRates.FirstOrDefaultAsync(x => x.Id == id); if (r == null) return NotFound();
        db.DairyRates.Remove(r); await db.SaveChangesAsync();
        return Back(nameof(Rates));
    }

    // ---- reports ----
    async Task<DairyReport> ReportAsync(DateTime? from, DateTime? to)
    {
        var cycle = DairyMath.Cycle(Today, await CycleDaysAsync());
        var f = from?.Date ?? cycle.From; var t = to?.Date ?? cycle.To;
        var bills = (await StatementsAsync(f, t)).Where(b => b.Member.IsActive || b.Closing != 0 || b.Milk.Count > 0).ToList();
        var days = bills.SelectMany(b => b.Milk).GroupBy(m => m.Date).OrderBy(g => g.Key).Select(g => (g.Key,
            g.Where(x => x.Shift == MilkShift.Morning).Sum(x => x.Litres), g.Where(x => x.Shift == MilkShift.Evening).Sum(x => x.Litres),
            Math.Round(g.Sum(x => x.Fat * x.Litres) / g.Sum(x => x.Litres), 2), g.Sum(x => x.Amount))).ToList();
        var sales = await db.DairySales.AsNoTracking().Where(s => s.Date >= f && s.Date <= t).ToListAsync();
        var delivered = await db.DairyDeliveries.AsNoTracking().Where(d => d.Date >= f && d.Date <= t).Select(d => new { d.Amount, d.Litres }).ToListAsync();
        var expenses = (await db.DairyExpenses.AsNoTracking().Where(x => x.Date >= f && x.Date <= t).Select(x => x.Amount).ToListAsync()).Sum();
        return new(f, t, bills, days, bills.Sum(b => b.MilkAmount + b.Bonus),
            sales.Where(s => s.Kind == DairySaleKind.Union).Sum(s => s.Amount), sales.Where(s => s.Kind != DairySaleKind.Union).Sum(s => s.Amount), delivered.Sum(d => d.Amount),
            sales.Where(s => s.Kind == DairySaleKind.Union).Sum(s => s.Quantity), delivered.Sum(d => d.Litres), expenses,
            await db.DairyProfiles.Select(p => p.LockedUpto).FirstOrDefaultAsync());
    }

    public async Task<IActionResult> Reports(DateTime? from, DateTime? to)
    {
        ViewBag.Dairy = await DairyNameAsync();
        return View(await ReportAsync(from, to));
    }

    public async Task<IActionResult> Csv(DateTime? from, DateTime? to)
    {
        var r = await ReportAsync(from, to);
        static string N(decimal d) => d.ToString("0.##", CultureInfo.InvariantCulture);
        var csv = new StringBuilder("Code,Name,Phone,Litres,Milk amount,Opening,Bonus,Deductions,Paid,Balance\r\n");
        foreach (var b in r.Bills) csv.Append(string.Join(",", b.Member.Code, DairyRules.Cell(b.Member.Name), DairyRules.Cell(b.Member.Phone), N(b.Litres), N(b.MilkAmount), N(b.Opening), N(b.Bonus), N(b.Cuts), N(b.Paid), N(b.Closing))).Append("\r\n");
        return File(DairyRules.Utf8(csv), "text/csv", $"dairy-{r.From:yyyyMMdd}-{r.To:yyyyMMdd}.csv");
    }

    /// <summary>Closes the books up to a past day. Passing no day opens them again.</summary>
    [HttpPost]
    public async Task<IActionResult> Lock(DateTime? upto)
    {
        if (upto?.Date >= Today) return Back(nameof(Reports), null, "Dy.LockPast");
        var p = await db.DairyProfiles.FirstOrDefaultAsync();
        if (p == null) db.DairyProfiles.Add(p = new DairyProfile { Name = await DairyNameAsync() });
        p.LockedUpto = upto?.Date; await db.SaveChangesAsync();
        return Back(nameof(Reports));
    }

    [HttpPost]
    public async Task<IActionResult> Bonus(DateTime from, DateTime to, decimal perLitre, decimal minFat)
    {
        if (from > to || perLitre <= 0 || perLitre > 50 || minFat < 0 || minFat > 15) return Back(nameof(Reports), null, "Dy.BadEntry");
        if (await LockedAsync(Today)) return Back(nameof(Reports), null, "Dy.Locked");
        var note = $"{from:dd-MM-yyyy} – {to:dd-MM-yyyy}"; var name = await DairyNameAsync();
        var done = (await db.DairyAdjustments.Where(a => a.Kind == DairyAdjustKind.Bonus && a.Note == note).Select(a => a.MemberId).ToListAsync()).ToHashSet();
        var given = new List<(DairyMember, DairyAdjustment)>();
        foreach (var b in await StatementsAsync(from.Date, to.Date))
        {
            if (done.Contains(b.Member.Id) || b.Litres <= 0 || b.Milk.Sum(x => x.Fat * x.Litres) / b.Litres < minFat) continue;
            var a = new DairyAdjustment { MemberId = b.Member.Id, Kind = DairyAdjustKind.Bonus, Date = Today, Amount = Math.Round(b.Litres * perLitre, 2), Note = note };
            db.DairyAdjustments.Add(a); given.Add((b.Member, a));
        }
        await db.SaveChangesAsync();
        foreach (var (m, a) in given) await TellAsync(m, $"act:adj:{a.Id}", "Dy.NotifyAccount", $"{name} · ₹{a.Amount:0.##} · {note}");
        TempData["Sent"] = given.Count;
        return Back(nameof(Reports));
    }

    // ---- paying a whole cycle ----
    public async Task<IActionResult> Payouts(DateTime? from, DateTime? to)
    {
        var cycle = DairyMath.Cycle(Today, await CycleDaysAsync());
        var f = from?.Date ?? cycle.From; var t = to?.Date ?? cycle.To;
        ViewBag.From = f; ViewBag.To = t;
        var rows = (await StatementsAsync(f, t)).Where(b => DairyMath.Suggested(b) > 0).ToList();
        ViewBag.Qr = rows.Where(b => b.Member.UpiId != null).Select(b => (b.Member.Id, Pay: UpiImage(b.Member.UpiId!, b.Member.Name, DairyMath.Suggested(b)))).Where(x => x.Pay != null).ToDictionary(x => x.Id, x => x.Pay!);
        return View(rows);
    }

    [HttpPost]
    public async Task<IActionResult> PayAll(DateTime from, DateTime to, Guid[]? ids, string? mode)
    {
        var values = new { from = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), to = to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) };
        if (ids is not { Length: > 0 }) return Back(nameof(Payouts), values, "Dy.ChooseMember");
        if (await LockedAsync(Today)) return Back(nameof(Payouts), values, "Dy.Locked");
        var name = await DairyNameAsync(); var paid = new List<(DairyMember, DairyPayment)>();
        // the amounts are worked out again here, never taken from the page
        foreach (var b in (await StatementsAsync(from.Date, to.Date)).Where(b => ids.Contains(b.Member.Id)))
        {
            var amount = Math.Round(DairyMath.Suggested(b), 2); if (amount <= 0) continue;
            var p = new DairyPayment { MemberId = b.Member.Id, Amount = amount, Date = Today, Mode = Mode(mode), Note = $"{from:dd-MM} – {to:dd-MM-yyyy}" };
            db.DairyPayments.Add(p); paid.Add((b.Member, p));
        }
        await db.SaveChangesAsync();
        foreach (var (m, p) in paid) await TellAsync(m, $"act:dpay:{p.Id}", "Dy.NotifyPaid", $"{name} · ₹{p.Amount:0.##} ({p.Mode}) · {p.Note}");
        return Back(nameof(Payouts), values);
    }

    public async Task<IActionResult> PayCsv(DateTime from, DateTime to)
    {
        var csv = new StringBuilder("Code,Name,UPI,Bank,Amount\r\n");
        foreach (var b in await StatementsAsync(from.Date, to.Date))
            if (DairyMath.Suggested(b) is > 0 and var amount) csv.Append(string.Join(",", b.Member.Code, DairyRules.Cell(b.Member.Name), DairyRules.Cell(b.Member.UpiId), DairyRules.Cell(b.Member.BankDetails), amount.ToString("0.00", CultureInfo.InvariantCulture))).Append("\r\n");
        return File(DairyRules.Utf8(csv), "text/csv", $"payments-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
    }

    // ---- messages ----
    public async Task<IActionResult> Messages()
    {
        ViewBag.Dairy = await DairyNameAsync();
        ViewBag.Text = TempData["DairyText"] as string;
        return View(await db.DairyMembers.AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Code).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Send(string? text, Guid[]? ids)
    {
        if (text?.Trim() is not { Length: > 0 } message || message.Length > 500) return Back(nameof(Messages), null, "Dy.BadEntry");
        var chosen = ids ?? Array.Empty<Guid>();
        var members = await db.DairyMembers.AsNoTracking().Where(m => m.IsActive && (chosen.Length == 0 || chosen.Contains(m.Id))).ToListAsync();
        var name = await DairyNameAsync(); var batch = Guid.NewGuid(); var sent = 0;
        foreach (var farmer in members.Where(m => m.LinkedTenantId != null).Select(m => m.LinkedTenantId!.Value).Distinct())
        {
            await notify.NotifyAsync(farmer, $"act:dmsg:{batch}", "Dy.NotifyMessage", $"{name}: {message}"); sent++;
        }
        TempData["DairyText"] = message; TempData["Sent"] = sent;
        return RedirectToAction(nameof(Messages));
    }

    // ---- profile and staff ----
    public async Task<IActionResult> Settings()
    {
        var p = await db.DairyProfiles.AsNoTracking().FirstOrDefaultAsync();
        ViewBag.Staff = await StaffAsync();
        return View(p ?? new DairyProfile { Name = await DairyNameAsync(), Phone = await db.Users.Where(u => u.Id == me.UserId).Select(u => u.PhoneNumber).FirstOrDefaultAsync() });
    }

    [HttpPost]
    public async Task<IActionResult> Settings(string? name, string? phone, string? village, string? upiId, int cycleDays)
    {
        if (Short(name) is not { } n || cycleDays is not (7 or 10 or 15 or 30)) return Back(nameof(Settings), null, "Dy.BadEntry");
        var p = await db.DairyProfiles.FirstOrDefaultAsync();
        if (p == null) db.DairyProfiles.Add(p = new DairyProfile());
        p.Name = n; p.Phone = Short(phone); p.Village = Short(village); p.UpiId = Short(upiId); p.CycleDays = cycleDays;
        await db.SaveChangesAsync();
        return Back(nameof(Settings));
    }

    async Task<List<AppUser>> StaffAsync() => (await users.GetUsersInRoleAsync(Roles.DairyStaff)).Where(u => u.TenantId == me.TenantId && u.PhoneNumber != null).OrderBy(u => u.FullName).ToList();

    [HttpPost]
    public async Task<IActionResult> AddStaff(string? name, string? phone, string? password)
    {
        var mobile = VetLedger.Last10(Digits(phone));
        if (Short(name) is not { } n || mobile == "" || string.IsNullOrEmpty(password)) return Back(nameof(Settings), null, "Dy.BadEntry");
        if ((await StaffAsync()).Count >= 5) return Back(nameof(Settings), null, "Dy.StaffLimit");
        var like = VetLedger.PhoneLike(mobile);
        if ((await users.Users.Where(u => u.PhoneNumber != null && EF.Functions.Like(u.PhoneNumber, like)).Select(u => u.PhoneNumber).ToListAsync()).Any(p => VetLedger.Last10(p) == mobile))
            return Back(nameof(Settings), null, "Auth.PhoneUsed");
        var email = $"{Guid.NewGuid():N}{AppUserEmail.NoEmail}";
        var u = new AppUser { UserName = email, Email = email, PhoneNumber = mobile, FullName = n, TenantId = me.TenantId, PrivacyConsent = true, ConsentAtUtc = DateTime.UtcNow, OnboardingComplete = true };
        if (!(await users.CreateAsync(u, password)).Succeeded) return Back(nameof(Settings), null, "Dy.WeakPassword");
        await users.AddToRoleAsync(u, Roles.DairyStaff);
        return Back(nameof(Settings));
    }

    [HttpPost]
    public async Task<IActionResult> RemoveStaff(Guid id)
    {
        var u = (await StaffAsync()).FirstOrDefault(x => x.Id == id); if (u == null) return NotFound();
        // the account stays for the record but can no longer sign in, and its mobile number is free again
        u.PhoneNumber = null; u.LockoutEnabled = true; u.LockoutEnd = DateTimeOffset.MaxValue;
        await users.UpdateSecurityStampAsync(u);
        return Back(nameof(Settings));
    }
}

/// <summary>What a farmer sees: their own milk at each dairy, never anybody else's.</summary>
[Authorize, HasPermission(Modules2.Dairy, "View")]
public class MyDairyController(DairyFarmerService dairies, ICurrentUser me, AppDbContext db, VisitNotifier notify) : Controller
{
    async Task<DairyHistory> LinesAsync(Guid? id, DateTime? from, DateTime? to, DairyLineType? type)
    {
        var mine = await dairies.MembershipsAsync(me.TenantId);
        if (id != null) mine = mine.Where(m => m.Member.Id == id).ToList();
        var lines = new List<DairyLine>();
        foreach (var m in mine) lines.AddRange(await dairies.HistoryAsync(m.Member, m.Dairy));
        return DairyHistory.Of(lines, from, to, type, id, id != null && mine.Count == 1 ? mine[0].Dairy : "");
    }

    public async Task<IActionResult> Index()
    {
        var today = IndiaTime.Now.Date;
        var list = new List<(string Dairy, string? Phone, DairyStatement Statement)>();
        foreach (var m in await dairies.MembershipsAsync(me.TenantId))
        {
            var cycle = DairyMath.Cycle(today, m.CycleDays);
            list.Add((m.Dairy, m.DairyPhone, await dairies.StatementAsync(m.Member, cycle.From, cycle.To)));
        }
        ViewBag.Waiting = await dairies.WaitingAsync(me.TenantId);
        return View(list);
    }

    /// <summary>The code from the dairy proves the account is this farmer's. Rate limited so it cannot be guessed.</summary>
    [HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> Link(string? code)
    {
        var digits = string.Concat((code ?? "").Where(char.IsDigit).Select(c => (int)char.GetNumericValue(c)));
        if (await dairies.LinkAsync(me.TenantId, digits)) TempData["ok"] = "Common.Saved"; else TempData["Err"] = "Dy.BadCode";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(Guid id, DateTime? from, DateTime? to)
    {
        var mine = (await dairies.MembershipsAsync(me.TenantId)).FirstOrDefault(m => m.Member.Id == id);
        if (mine.Member == null) return NotFound();
        var cycle = DairyMath.Cycle(IndiaTime.Now.Date, mine.CycleDays);
        ViewBag.Dairy = mine.Dairy;
        ViewBag.Requests = await dairies.RequestsAsync(mine.Member);
        ViewBag.Rates = await dairies.RatesAsync(mine.Member.TenantId, IndiaTime.Now.Date);
        return View(await dairies.StatementAsync(mine.Member, from?.Date ?? cycle.From, to?.Date ?? cycle.To));
    }

    /// <summary>Each animal's milk money less what was spent on it, from the farmer's own livestock records.</summary>
    public async Task<IActionResult> Animals(string? month)
    {
        var today = IndiaTime.Now.Date;
        var start = DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : new DateTime(today.Year, today.Month, 1);
        var end = start.AddMonths(1);
        var animals = await db.Animals.AsNoTracking().OrderBy(a => a.TagNo).ToListAsync();
        var milk = (await db.MilkRecords.AsNoTracking().Where(m => m.Date >= start && m.Date < end).ToListAsync()).ToLookup(m => m.AnimalId);
        var care = (await db.VetRecords.AsNoTracking().Where(v => v.Date >= start && v.Date < end).ToListAsync()).ToLookup(v => v.AnimalId);
        ViewBag.Month = start;
        return View(animals.Select(a => new AnimalProfit(a, milk[a.Id].Sum(m => m.Litres), milk[a.Id].Sum(m => m.SoldLitres * m.RatePerLitre),
            care[a.Id].Where(v => v.Kind == VetKind.Feeding).Sum(v => v.Cost), care[a.Id].Where(v => v.Kind != VetKind.Feeding).Sum(v => v.Cost))).ToList());
    }

    /// <summary>Everything that ever happened, at one dairy or at all of them.</summary>
    public async Task<IActionResult> History(Guid? id, DateTime? from, DateTime? to, DairyLineType? type) => View(await LinesAsync(id, from, to, type));

    public async Task<IActionResult> Csv(Guid? id, DateTime? from, DateTime? to, DairyLineType? type) => File((await LinesAsync(id, from, to, type)).Csv(), "text/csv", "my-dairy.csv");

    [HttpPost]
    public async Task<IActionResult> Ask(Guid id, DairyRequestKind kind, decimal amount, string? message)
    {
        var mine = (await dairies.MembershipsAsync(me.TenantId)).FirstOrDefault(m => m.Member.Id == id);
        if (mine.Member == null) return NotFound();
        var text = message?.Trim() ?? "";
        if (!Enum.IsDefined(kind) || amount < 0 || amount > 10_000_000 || text.Length > 300 || (text == "" && amount == 0) || (kind == DairyRequestKind.Advance && amount <= 0)) TempData["Err"] = "Dy.BadEntry";
        else if ((await dairies.RequestsAsync(mine.Member)).Count(r => r.Status == DairyRequestStatus.Pending) >= 5) TempData["Err"] = "Dy.TooMany";
        else
        {
            var r = new DairyRequest { TenantId = mine.Member.TenantId, MemberId = id, Kind = kind, Amount = Math.Round(amount, 2), Message = text };
            db.DairyRequests.Add(r); await db.SaveChangesAsync();
            await notify.NotifyAsync(mine.Member.TenantId, $"act:dreq:{r.Id}", "Dy.NotifyRequest", $"{mine.Member.Code} {mine.Member.Name} · {(r.Amount > 0 ? $"₹{r.Amount:0.##} · " : "")}{r.Message}");
            TempData["ok"] = "Dy.RequestSent";
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}
