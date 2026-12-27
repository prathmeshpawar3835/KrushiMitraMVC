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
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public class InseminationVm
{
    public DateTime Date { get; set; } = IndiaTime.Now.Date;
    [Required(ErrorMessage = "Val.Required"), StringLength(80)] public string FarmerName { get; set; } = "";
    [RegularExpression(@"^\+?[0-9 ]{10,15}$", ErrorMessage = "Val.Invalid")] public string? FarmerPhone { get; set; }
    [StringLength(60)] public string? Village { get; set; }
    public Species Animal { get; set; } = Species.Cow;
    [StringLength(40)] public string? AnimalTag { get; set; }
    [StringLength(60)] public string? SemenNo { get; set; }
}
public record HistoryRow(VetCase Case, List<VetCaseMedicine> Medicines);
public record DueRow(KhataParty Party, decimal Balance, int Days);
public record MonthReport(DateTime Month, int Cases, decimal Billed, decimal Collected, decimal Purchases, int Inseminations, List<(string Name, int Count)> Diseases, List<(string Name, decimal Quantity, decimal Amount)> Medicines);

/// <summary>Follow-ups, inseminations, animal history, dues and the monthly report. Everything is read and written through the vet's own tenant.</summary>
[Authorize]
public class VetCareController(AppDbContext db, ICurrentUser me) : Controller
{
    /// <summary>Approximate days to calving; shown to the vet as an estimate only.</summary>
    public static int GestationDays(Species s) => s switch { Species.Buffalo => 310, Species.Goat => 150, Species.Sheep => 147, _ => 283 };

    /// <summary>A farmer account is linked only if that farmer has asked this vet for a visit with the same phone number,
    /// so a number typed by the vet can never send messages to a stranger.</summary>
    public static async Task<Guid?> LinkedFarmerAsync(AppDbContext db, Guid vetTenant, string? phone)
    {
        static string Last10(string? p) { var d = new string((p ?? "").Where(char.IsDigit).ToArray()); return d.Length >= 10 ? d[^10..] : ""; }
        var wanted = Last10(phone); if (wanted == "") return null;
        var visits = await db.VetVisits.IgnoreQueryFilters().AsNoTracking().Where(v => !v.IsDeleted && v.VetTenantId == vetTenant).Select(v => new { v.TenantId, v.FarmerPhone }).ToListAsync();
        return visits.FirstOrDefault(v => Last10(v.FarmerPhone) == wanted)?.TenantId;
    }

    // ---- follow-ups ----
    /// <summary>Money farmers say they gave this vet. It enters the udhari vahi only when the vet says it arrived.</summary>
    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Receipts() => View(await db.VetPayments.IgnoreQueryFilters().AsNoTracking().Where(p => !p.IsDeleted && p.VetTenantId == me.TenantId).OrderBy(p => p.Status).ThenByDescending(p => p.CreatedAtUtc).PageAsync(HttpContext));

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Confirm(Guid id, bool received, [FromServices] VetAccountNotifier farmers)
    {
        var p = await db.VetPayments.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && x.VetTenantId == me.TenantId); if (p == null) return NotFound();
        if (p.Status != VetPaymentStatus.Waiting) return BadRequest();
        p.Status = received ? VetPaymentStatus.Received : VetPaymentStatus.NotReceived;
        if (received)
        {
            // the vahi page that already holds this farmer's bills, else one with their number, else a new one
            var theirs = await db.VetBillLinks.IgnoreQueryFilters().Where(l => l.TenantId == p.TenantId && l.VetTenantId == me.TenantId && !l.IsDeleted).Select(l => "vetcase:" + l.CaseId).ToListAsync();
            var parties = await db.KhataParties.Where(x => x.Kind == PartyKind.Customer).ToListAsync();
            var billed = (await db.KhataEntries.Where(e => e.ClientRequestId != null && e.ClientRequestId.StartsWith("vetcase:")).ToListAsync()).FirstOrDefault(e => theirs.Contains(e.ClientRequestId!, StringComparer.OrdinalIgnoreCase));
            var number = VetLedger.Last10(p.FarmerPhone);
            var party = parties.FirstOrDefault(x => x.Id == billed?.PartyId) ?? parties.FirstOrDefault(x => number != "" && VetLedger.Last10(x.Phone) == number);
            if (party == null) db.KhataParties.Add(party = new KhataParty { Name = p.FarmerName, Phone = p.FarmerPhone, Kind = PartyKind.Customer });
            db.KhataEntries.Add(new KhataEntry { PartyId = party.Id, Gave = false, Amount = p.Amount, Date = p.Date, Note = p.Note, ClientRequestId = $"vetpay:{p.Id}" });
        }
        await db.SaveChangesAsync();
        await farmers.TellAsync(p.TenantId, $"pay:{p.Id}:{p.Status}", received ? "Vp.Confirmed" : "Vp.Refused", $"₹{p.Amount:N0} · {p.Date:dd-MM-yyyy}");
        return RedirectToAction(nameof(Receipts));
    }

    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> FollowUps() => View((await db.VetFollowUps.AsNoTracking().ToListAsync()).OrderBy(x => x.Done).ThenBy(x => x.Date).Take(200).ToList());

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> FollowUpDone(Guid id)
    {
        var x = await db.VetFollowUps.FirstOrDefaultAsync(v => v.Id == id); if (x == null) return NotFound();
        x.Done = true; await db.SaveChangesAsync(); return RedirectToAction(nameof(FollowUps));
    }

    // ---- artificial insemination ----
    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Inseminations()
    {
        ViewBag.Rows = await db.VetInseminations.AsNoTracking().OrderByDescending(x => x.Date).Take(300).ToListAsync();
        return View(new InseminationVm());
    }

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Inseminate(InseminationVm m)
    {
        if (!ModelState.IsValid || m.Date > IndiaTime.Now.Date || m.Date < IndiaTime.Now.Date.AddYears(-1)) { TempData["Err"] = "Vc.CheckAi"; return RedirectToAction(nameof(Inseminations)); }
        db.VetInseminations.Add(new VetInsemination
        {
            Date = m.Date, FarmerName = m.FarmerName.Trim(), FarmerPhone = m.FarmerPhone?.Trim(), Village = m.Village?.Trim(), Animal = m.Animal, AnimalTag = m.AnimalTag, SemenNo = m.SemenNo,
            CheckDate = m.Date.AddDays(90), ExpectedCalving = m.Date.AddDays(GestationDays(m.Animal)), FarmerTenantId = await LinkedFarmerAsync(db, me.TenantId, m.FarmerPhone)
        });
        await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Inseminations));
    }

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> InseminationResult(Guid id, InseminationOutcome result)
    {
        var x = await db.VetInseminations.FirstOrDefaultAsync(v => v.Id == id); if (x == null) return NotFound();
        if (!Enum.IsDefined(result)) return BadRequest();
        x.Result = result; await db.SaveChangesAsync(); return RedirectToAction(nameof(Inseminations));
    }

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> DeleteInsemination(Guid id)
    {
        var x = await db.VetInseminations.FirstOrDefaultAsync(v => v.Id == id); if (x == null) return NotFound();
        db.VetInseminations.Remove(x); await db.SaveChangesAsync(); return RedirectToAction(nameof(Inseminations));
    }

    // ---- history of one farmer / animal ----
    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> History(string? q)
    {
        q = q?.Trim(); ViewBag.Q = q;
        var rows = new List<HistoryRow>(); var ai = new List<VetInsemination>();
        if (!string.IsNullOrEmpty(q))
        {
            bool Hit(string? s) => s?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false;
            var cases = (await db.VetCases.AsNoTracking().ToListAsync()).Where(c => Hit(c.FarmerName) || Hit(c.FarmerPhone) || Hit(c.AnimalTag)).OrderByDescending(c => c.Date).Take(100).ToList();
            var ids = cases.Select(c => c.Id).ToList();
            var meds = (await db.VetCaseMedicines.AsNoTracking().Where(l => ids.Contains(l.CaseId)).ToListAsync()).ToLookup(l => l.CaseId);
            rows = cases.Select(c => new HistoryRow(c, meds[c.Id].ToList())).ToList();
            ai = (await db.VetInseminations.AsNoTracking().ToListAsync()).Where(c => Hit(c.FarmerName) || Hit(c.FarmerPhone) || Hit(c.AnimalTag)).OrderByDescending(c => c.Date).ToList();
        }
        ViewBag.Ai = ai; return View(rows);
    }

    // ---- money still to come ----
    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Dues()
    {
        var parties = await db.KhataParties.AsNoTracking().Where(p => p.Kind == PartyKind.Customer).ToListAsync();
        var entries = (await db.KhataEntries.AsNoTracking().ToListAsync()).ToLookup(e => e.PartyId);
        var today = IndiaTime.Now.Date; var rows = new List<DueRow>();
        foreach (var p in parties)
        {
            var balance = entries[p.Id].Sum(e => e.Gave ? e.Amount : -e.Amount); if (balance <= 0) continue;
            // money received pays off the oldest amounts first; the age is that of the oldest amount still unpaid
            var received = entries[p.Id].Where(e => !e.Gave).Sum(e => e.Amount); var since = today;
            foreach (var e in entries[p.Id].Where(e => e.Gave).OrderBy(e => e.Date))
            { if (received >= e.Amount) { received -= e.Amount; continue; } since = e.Date.Date; break; }
            rows.Add(new DueRow(p, balance, Math.Max(0, (today - since).Days)));
        }
        return View(rows.OrderByDescending(r => r.Days).ThenByDescending(r => r.Balance).ToList());
    }

    // ---- monthly report ----
    async Task<MonthReport> ReportFor(string? month)
    {
        var today = IndiaTime.Now.Date;
        if (!DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var from) || from.Year < 2000 || from.Year > 2100) from = new DateTime(today.Year, today.Month, 1);
        var to = from.AddMonths(1);
        var cases = await db.VetCases.AsNoTracking().Where(c => c.Date >= from && c.Date < to).ToListAsync();
        var ids = cases.Select(c => c.Id).ToList();
        var meds = await db.VetCaseMedicines.AsNoTracking().Where(l => ids.Contains(l.CaseId)).ToListAsync();
        var buys = (await db.VetPurchases.AsNoTracking().Where(p => p.Date >= from && p.Date < to).Select(p => p.Total).ToListAsync()).Sum();
        var ai = await db.VetInseminations.CountAsync(x => x.Date >= from && x.Date < to);
        return new(from, cases.Count, cases.Sum(c => c.Total), cases.Sum(c => c.Paid), buys, ai,
            cases.GroupBy(c => c.Disease.Trim(), StringComparer.OrdinalIgnoreCase).Select(g => (g.Key, g.Count())).OrderByDescending(x => x.Item2).Take(10).ToList(),
            meds.GroupBy(l => l.Name).Select(g => (g.Key, g.Sum(l => l.Quantity), g.Sum(l => l.Amount))).OrderByDescending(x => x.Item3).Take(10).ToList());
    }

    [HasPermission(Modules2.Vets, "Manage")] public async Task<IActionResult> Report(string? month) => View(await ReportFor(month));

    /// <summary>Every bill of the month, as a file that opens in Excel.</summary>
    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> ReportCsv(string? month)
    {
        var from = (await ReportFor(month)).Month; var to = from.AddMonths(1);
        var sb = new StringBuilder("Date,Farmer,Village,Animal,Disease,VisitFee,Medicines,Total,Paid,Balance\n");
        foreach (var c in await db.VetCases.AsNoTracking().Where(c => c.Date >= from && c.Date < to).OrderBy(c => c.Date).ToListAsync())
            sb.AppendLine(string.Join(",", new[] { c.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Safe(c.FarmerName), Safe(c.Village ?? ""), c.Animal.ToString(), Safe(c.Disease) }
                .Concat(new[] { c.VisitFee, c.MedicineTotal, c.Total, c.Paid, c.Total - c.Paid }.Select(x => x.ToString(CultureInfo.InvariantCulture)))));
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(), "text/csv; charset=utf-8", $"vet-{from:yyyy-MM}.csv");
    }
    // Guard against CSV/Excel formula injection
    static string Safe(string s) { s = s.Replace("\"", "\"\""); if (s.Length > 0 && "=+-@".Contains(s[0])) s = "'" + s; return $"\"{s}\""; }
}
