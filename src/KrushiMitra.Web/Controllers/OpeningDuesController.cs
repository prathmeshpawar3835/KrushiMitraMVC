using System.Globalization;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace KrushiMitra.Web.Controllers;

/// <summary>One customer's old udhari, from the file, the form or the check screen. Everything is text so a wrong value can be put right.</summary>
public class OldDueRow
{
    public int No { get; set; }
    public string? Name { get; set; }
    public string? Amount { get; set; }
    public string? Phone { get; set; }
    public string? Village { get; set; }
    public string? Detail { get; set; }
    /// <summary>For a name that clashes: "new" (another person), "skip", or the id of the customer it is.</summary>
    public string? Choice { get; set; }
}
public record DueMatch(Guid Id, string Name, string? Village, decimal Balance);
/// <param name="Problem">Resource key of what is wrong, or null.</param>
public record DueCheck(OldDueRow Row, string? Problem, bool Clash, List<DueMatch> Matches);
public record DueReview(Guid Batch, DateTime Date, List<DueCheck> Rows, int Added);

/// <summary>Udhari that existed before the app: from Excel or typed. A name that is already a customer is never added
/// by itself; it waits until the user says who it is.</summary>
[Authorize]
public class OpeningDuesController(AppDbContext db, IStringLocalizer<SharedResource> L, VetAccountNotifier farmers) : Controller
{
    [HasPermission(Modules2.Khata, "Add")]
    public IActionResult Index() => View();

    [HasPermission(Modules2.Khata, "Add")]
    public IActionResult Sample() => Sheet(new[] { Header() }, "udhari-namuna.xlsx");

    string[] Header() => new[] { L["Common.Name"].Value, L["Od.Amount"].Value, L["Auth.Phone"].Value, L["Auth.Village"].Value, L["Od.Detail"].Value };
    FileContentResult Sheet(IEnumerable<IEnumerable<string?>> rows, string name) => File(DuesSheet.Write(rows), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name);

    static string Clean(string? s) => string.Join(' ', (s ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    static string Key(string? s) => Clean(s).Normalize().ToUpperInvariant();
    /// <summary>"Ramesh Patil (Mali vasti)" is still a Ramesh Patil.</summary>
    static string Base(string? s) { var n = Clean(s); var i = n.IndexOf('('); return Key(i > 0 && n.EndsWith(')') ? n[..i] : n); }
    static string Full(OldDueRow r) => Clean(r.Detail).Length == 0 ? Clean(r.Name) : $"{Clean(r.Name)} ({Clean(r.Detail)})";
    static string Digits(string? s) => new((s ?? "").Select(c => c is >= '०' and <= '९' ? (char)('0' + (c - '०')) : c).ToArray());

    static decimal? Money(string? s) =>
        decimal.TryParse(Digits(s).Replace(",", "").Replace("₹", "").Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var d) && d > 0 && d <= 10_000_000 ? Math.Round(d, 2) : null;

    static string? Mobile(string? s) => Digits(s).Replace(" ", "").Replace("-", "") is { Length: > 0 } p ? p : null;

    static string? ProblemOf(OldDueRow r)
    {
        var name = Clean(r.Name);
        if (name.Length == 0 || name.All(c => c == '?') || Full(r).Length > 80) return "Od.BadName";
        if (Money(r.Amount) == null) return "Khata.BadAmount";
        if (Mobile(r.Phone) is { } p && (p.TrimStart('+').Length is < 10 or > 13 || !p.TrimStart('+').All(char.IsAsciiDigit))) return "Od.BadPhone";
        return Clean(r.Village).Length > 80 ? "Val.Invalid" : null;
    }

    async Task<List<(KhataParty Party, decimal Balance)>> CustomersAsync()
    {
        var parties = await db.KhataParties.Where(p => p.Kind == PartyKind.Customer).ToListAsync();
        var balance = (await db.KhataEntries.AsNoTracking().Select(e => new { e.PartyId, e.Gave, e.Amount }).ToListAsync()).ToLookup(e => e.PartyId);
        return parties.Select(p => (p, balance[p.Id].Sum(e => e.Gave ? e.Amount : -e.Amount))).ToList();
    }

    static List<DueCheck> Check(List<OldDueRow> rows, List<(KhataParty Party, decimal Balance)> customers)
    {
        var existing = customers.ToLookup(c => Base(c.Party.Name));
        var twice = rows.GroupBy(r => Base(r.Name)).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        return rows.Select(r =>
        {
            var key = Base(r.Name);
            var matches = existing[key].Select(c => new DueMatch(c.Party.Id, c.Party.Name, c.Party.Village, c.Balance)).ToList();
            return new DueCheck(r, ProblemOf(r), matches.Count > 0 || twice.Contains(key), matches);
        }).ToList();
    }

    ViewResult Review(Guid batch, DateTime date, List<DueCheck> rows, int added) => View("Review", new DueReview(batch, date, rows, added));

    IActionResult Back(string error) { TempData["Err"] = error; return RedirectToAction(nameof(Index)); }

    /// <summary>Reads the file and shows what would happen. Nothing is saved here.</summary>
    [HttpPost, HasPermission(Modules2.Khata, "Add"), RequestSizeLimit(2_000_000)]
    public async Task<IActionResult> Upload(IFormFile? file, DateTime? date)
    {
        if (file == null || file.Length == 0 || file.Length > 1_000_000) return Back("Od.BadFile");
        List<string[]>? sheet;
        using (var stream = file.OpenReadStream()) sheet = DuesSheet.Read(stream, file.FileName);
        if (sheet == null) return Back("Od.BadFile");
        // the first line is the heading unless it already holds an amount
        if (sheet.Count > 0 && Money(sheet[0][1]) == null) sheet.RemoveAt(0);
        if (sheet.Count == 0) return Back("Od.Empty");
        if (sheet.Count > DuesSheet.MaxRows) return Back("Od.TooMany");
        var rows = sheet.Select((c, i) => new OldDueRow { No = i, Name = Clean(c[0]), Amount = Clean(c[1]), Phone = Clean(c[2]), Village = Clean(c[3]), Detail = Clean(c[4]) }).ToList();
        var checks = Check(rows, await CustomersAsync());
        // two people of one name already told apart in the file, and neither is in the book yet
        foreach (var c in checks.Where(c => c.Clash && c.Matches.Count == 0 && Clean(c.Row.Detail).Length > 0)) c.Row.Choice = "new";
        return Review(Guid.NewGuid(), Day(date), checks, 0);
    }

    static DateTime Day(DateTime? d) { var today = IndiaTime.Now.Date; return d is { } x && x.Date <= today && x.Year >= 2000 ? x.Date : today; }

    /// <summary>Saves every row that is clear; the others stay on the screen with the reason.</summary>
    [HttpPost, HasPermission(Modules2.Khata, "Add"), RequestFormLimits(ValueCountLimit = 12000)]
    public async Task<IActionResult> Save(Guid batch, DateTime? date, List<OldDueRow> rows)
    {
        if (batch == Guid.Empty || rows.Count == 0 || rows.Count > DuesSheet.MaxRows) return Back("Od.Empty");
        var on = Day(date);
        var customers = await CustomersAsync();
        var names = customers.Select(c => Key(c.Party.Name)).ToHashSet();
        var tag = $"open:{batch:N}:";
        var done = (await db.KhataEntries.Where(e => e.ClientRequestId != null && e.ClientRequestId.StartsWith(tag)).Select(e => e.ClientRequestId!).ToListAsync()).ToHashSet();
        var left = new List<OldDueRow>(); var added = 0;
        var told = new List<(Guid Party, decimal Amount)>();
        foreach (var c in Check(rows, customers))
        {
            var r = c.Row; var id = tag + r.No;
            if (r.Choice == "skip" || done.Contains(id)) continue; // left out on purpose, or already saved by a second click
            if (c.Problem != null) { left.Add(r); continue; }
            KhataParty? party = null;
            if (c.Clash && Guid.TryParse(r.Choice, out var chosen))
                party = customers.FirstOrDefault(x => x.Party.Id == chosen && Base(x.Party.Name) == Base(r.Name)).Party;
            else if (!c.Clash || (r.Choice == "new" && Clean(r.Detail).Length > 0))
            {
                if (names.Add(Key(Full(r)))) db.KhataParties.Add(party = new KhataParty { Name = Full(r), Kind = PartyKind.Customer, Phone = Mobile(r.Phone), Village = Clean(r.Village) is { Length: > 0 } v ? v : null });
            }
            if (party == null) { left.Add(r); continue; }
            if (party.Phone == null) party.Phone = Mobile(r.Phone);
            db.KhataEntries.Add(new KhataEntry { PartyId = party.Id, Gave = true, Amount = Money(r.Amount)!.Value, Date = on, Note = L["Od.Note"], ClientRequestId = id });
            added++; told.Add((party.Id, Money(r.Amount)!.Value));
        }
        await db.SaveChangesAsync();
        foreach (var t in told) await farmers.PartyChangedAsync(t.Party, "Vn.Opening", t.Amount);
        if (left.Count == 0) { TempData["ok"] = "Common.Saved"; return Redirect("/Khata"); }
        ModelState.Clear(); // the screen is rebuilt from the rows that are left
        return Review(batch, on, Check(left, await CustomersAsync()), added);
    }

    /// <summary>The names still waiting, in the same columns as the sample, so the file can be corrected and uploaded again.</summary>
    [HttpPost, HasPermission(Modules2.Khata, "Add"), RequestFormLimits(ValueCountLimit = 12000)]
    public async Task<IActionResult> Pending(List<OldDueRow> rows)
    {
        var waiting = Check(rows.Take(DuesSheet.MaxRows).ToList(), await CustomersAsync()).Where(c => c.Clash || c.Problem != null);
        return Sheet(waiting.Select(c => new[] { c.Row.Name, c.Row.Amount, c.Row.Phone, c.Row.Village, c.Row.Detail, L[c.Problem ?? "Od.Clash"].Value }.AsEnumerable()).Prepend(Header()), "udhari-baki-nave.xlsx");
    }
}
