using System.ComponentModel.DataAnnotations;
using KrushiMitra.Application.Calculators;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public class PartyVm
{
    [Required, StringLength(80)] public string Name { get; set; } = "";
    [RegularExpression(@"^\+?[0-9 ]{10,15}$")] public string? Phone { get; set; }
    public PartyKind Kind { get; set; } = PartyKind.Customer;
    [StringLength(80)] public string? Village { get; set; }
}
public record PartyRow(KhataParty Party, decimal Balance, DateTime? Last);
public record StatementRow(KhataEntry Entry, decimal Balance);

/// <summary>Balance = given - received. Positive: the party owes me. Negative: I owe the party.</summary>
[Authorize]
public class KhataController(AppDbContext db, KrushiMitra.Application.Abstractions.ICurrentUser me, VetLedger ledger, VetAccountNotifier farmers) : Controller
{
    [HasPermission(Modules2.Khata, "View")]
    public async Task<IActionResult> Index(string? q)
    {
        var parties = await db.KhataParties.AsNoTracking().ToListAsync();
        // the database adds up each account (at most two rows each); as floating point, because SQLite cannot add decimals
        var sums = (await db.KhataEntries.GroupBy(e => new { e.PartyId, e.Gave }).Select(g => new { g.Key.PartyId, g.Key.Gave, Sum = g.Sum(e => (double)e.Amount), Last = g.Max(e => e.Date) }).ToListAsync()).ToLookup(e => e.PartyId);
        var rows = parties.Select(p => new PartyRow(p, sums[p.Id].Sum(e => (e.Gave ? 1 : -1) * Math.Round((decimal)e.Sum, 2)), sums[p.Id].Select(e => (DateTime?)e.Last).Max())).ToList();
        ViewBag.Receive = rows.Where(r => r.Balance > 0).Sum(r => r.Balance); ViewBag.Pay = -rows.Where(r => r.Balance < 0).Sum(r => r.Balance); ViewBag.Q = q;
        if (!string.IsNullOrWhiteSpace(q)) rows = rows.Where(r => r.Party.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || (r.Party.Phone?.Contains(q) ?? false)).ToList();
        return View(rows.OrderByDescending(r => Math.Abs(r.Balance)).ThenBy(r => r.Party.Name).ToList());
    }

    [HttpPost, HasPermission(Modules2.Khata, "Add")]
    public async Task<IActionResult> AddParty(PartyVm m)
    {
        if (!ModelState.IsValid) { TempData["Err"] = "Khata.BadParty"; return RedirectToAction(nameof(Index)); }
        var p = new KhataParty { Name = m.Name.Trim(), Phone = m.Phone?.Replace(" ", ""), Kind = Enum.IsDefined(m.Kind) ? m.Kind : PartyKind.Other, Village = m.Village };
        db.KhataParties.Add(p); await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved";
        return RedirectToAction(nameof(Party), new { id = p.Id });
    }

    [HasPermission(Modules2.Khata, "View")]
    public async Task<IActionResult> Party(Guid id)
    {
        var p = await db.KhataParties.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id); if (p == null) return NotFound();
        // the running balance needs every amount, but only the entries on this page are read in full
        var all = await db.KhataEntries.AsNoTracking().Where(e => e.PartyId == id).OrderBy(e => e.Date).ThenBy(e => e.CreatedAtUtc).Select(e => new { e.Id, e.Gave, e.Amount }).ToListAsync();
        decimal bal = 0; var running = all.Select(e => (e.Id, Balance: bal += e.Gave ? e.Amount : -e.Amount)).Reverse().ToList();
        var shown = running.Paged(HttpContext);
        var ids = shown.Select(x => x.Id).ToList();
        var entries = await db.KhataEntries.AsNoTracking().Where(e => ids.Contains(e.Id)).ToDictionaryAsync(e => e.Id);
        ViewBag.Rows = new DbPage<StatementRow>(shown.Select(x => new StatementRow(entries[x.Id], x.Balance))); ViewBag.Balance = bal; return View(p);
    }

    [HttpPost, HasPermission(Modules2.Khata, "Add")]
    public async Task<IActionResult> AddEntry(Guid partyId, bool gave, decimal amount, DateTime? date, string? note, DateTime? dueDate, string? clientRequestId)
    {
        var p = await db.KhataParties.FirstOrDefaultAsync(x => x.Id == partyId); if (p == null) return NotFound();
        if (amount <= 0 || amount > 100_000_000 || decimal.Round(amount, 2) != amount) { TempData["Err"] = "Khata.BadAmount"; return RedirectToAction(nameof(Party), new { id = partyId }); }
        if (!string.IsNullOrEmpty(clientRequestId) && await db.KhataEntries.IgnoreQueryFilters().AnyAsync(e => e.TenantId == p.TenantId && e.ClientRequestId == clientRequestId))
            return RedirectToAction(nameof(Party), new { id = partyId }); // double submit
        if (p.Kind == PartyKind.Doctor && await ledger.IsRegisteredDoctorAsync(me.TenantId, p.Name, p.Phone)) { TempData["Err"] = "Vd.Registered.NoAdd"; return RedirectToAction(nameof(Party), new { id = partyId }); }
        db.KhataEntries.Add(new KhataEntry { TenantId = p.TenantId, PartyId = partyId, Gave = gave, Amount = amount, Date = date?.Date ?? DateTime.Today, Note = note?.Length > 200 ? note[..200] : note, ClientRequestId = string.IsNullOrEmpty(clientRequestId) ? null : clientRequestId });
        if (dueDate != null) p.DueDate = dueDate.Value.Date;
        await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved";
        await farmers.PartyChangedAsync(partyId, gave ? "Vn.Added" : "Vn.Received", amount);
        return RedirectToAction(nameof(Party), new { id = partyId });
    }

    [HttpPost, HasPermission(Modules2.Khata, "Delete")]
    public async Task<IActionResult> DeleteEntry(Guid id)
    {
        var e = await db.KhataEntries.FirstOrDefaultAsync(x => x.Id == id); if (e == null) return NotFound();
        db.KhataEntries.Remove(e); await db.SaveChangesAsync();
        await farmers.PartyChangedAsync(e.PartyId, "Vn.Removed", e.Amount);
        return RedirectToAction(nameof(Party), new { id = e.PartyId });
    }

    [HttpPost, HasPermission(Modules2.Khata, "Delete")]
    public async Task<IActionResult> DeleteParty(Guid id)
    {
        var p = await db.KhataParties.FirstOrDefaultAsync(x => x.Id == id); if (p == null) return NotFound();
        var bal = (await db.KhataEntries.Where(e => e.PartyId == id).ToListAsync()).Sum(e => e.Gave ? e.Amount : -e.Amount);
        if (bal != 0) { TempData["Err"] = "Khata.NotSettled"; return RedirectToAction(nameof(Party), new { id }); }
        db.KhataParties.Remove(p); await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }

    [HttpPost, HasPermission(Modules2.Khata, "Add")]
    public async Task<IActionResult> Speak(string? text)
    {
        var parties = (await db.KhataParties.AsNoTracking().Select(p => new { p.Id, p.Name }).ToListAsync()).Select(p => (p.Id, p.Name));
        var d = KhataVoiceParser.Parse(AiSafety.CleanQuestion(text), parties);
        ViewBag.Text = text; ViewBag.Parties = await db.KhataParties.AsNoTracking().OrderBy(p => p.Name).ToListAsync();
        return View(d);
    }

    /// <summary>WhatsApp/SMS numbers: a bare 10-digit number is treated as Indian.</summary>
    public static string WaNumber(string phone) { var n = new string(phone.Where(char.IsDigit).ToArray()); return n.Length == 10 ? "91" + n : n; }
}
