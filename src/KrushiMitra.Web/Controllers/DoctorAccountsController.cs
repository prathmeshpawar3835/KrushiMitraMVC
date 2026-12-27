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

public record OwnDoctor(KhataParty Party, decimal Billed, decimal Paid) { public decimal Due => Billed - Paid; }

/// <summary>The farmer's account with each doctor. Registered vets: read-only, from the vet's own books.
/// Other doctors: the farmer writes it, stored in the farmer's own udhari vahi (a bill is money the farmer owes).</summary>
[Authorize]
public class DoctorAccountsController(AppDbContext db, ICurrentUser me, VetLedger ledger) : Controller
{
    async Task<List<OwnDoctor>> OwnAsync()
    {
        var doctors = await db.KhataParties.AsNoTracking().Where(p => p.Kind == PartyKind.Doctor).ToListAsync();
        var entries = (await db.KhataEntries.AsNoTracking().ToListAsync()).ToLookup(e => e.PartyId);
        return doctors.Select(p => new OwnDoctor(p, entries[p.Id].Where(e => !e.Gave).Sum(e => e.Amount), entries[p.Id].Where(e => e.Gave).Sum(e => e.Amount))).OrderByDescending(d => d.Due).ToList();
    }

    [HasPermission(Modules2.Vets, "View")]
    public async Task<IActionResult> Index()
    {
        ViewBag.HasPhone = await ledger.OwnPhoneAsync(me.TenantId) != "";
        ViewBag.Own = await OwnAsync();
        return View(await ledger.ForFarmerAsync(me.TenantId));
    }

    [HasPermission(Modules2.Vets, "View")]
    public async Task<IActionResult> Vet(Guid id)
    {
        var account = (await ledger.ForFarmerAsync(me.TenantId)).FirstOrDefault(a => a.VetTenantId == id);
        if (account == null) return NotFound();
        var ids = account.Bills.Select(b => b.Case.Id).ToList();
        ViewBag.Photos = (await db.VetVisitPhotos.IgnoreQueryFilters().Where(p => !p.IsDeleted && ids.Contains(p.VisitId)).Select(p => p.VisitId).ToListAsync()).CountBy(x => x).ToDictionary(x => x.Key, x => x.Value);
        ViewBag.Upi = await Upi.ForAsync(db, id, account.Vet?.Name, account.Due, "KrushiMitra");
        return View(account);
    }

    /// <summary>One payment on paper, for the farmer who made it and the doctor it was made to.</summary>
    [HasPermission(Modules2.Vets, "View")]
    public async Task<IActionResult> Receipt(Guid id)
    {
        var p = await db.VetPayments.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && (x.TenantId == me.TenantId || x.VetTenantId == me.TenantId)); if (p == null) return NotFound();
        ViewBag.Vet = await db.VetProfiles.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(v => v.TenantId == p.VetTenantId && !v.IsDeleted);
        return View(p);
    }

    [HasPermission(Modules2.Khata, "View")]
    public async Task<IActionResult> Own(Guid id)
    {
        var party = await db.KhataParties.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && p.Kind == PartyKind.Doctor); if (party == null) return NotFound();
        ViewBag.Registered = await ledger.IsRegisteredDoctorAsync(me.TenantId, party.Name, party.Phone);
        ViewBag.Entries = (await db.KhataEntries.AsNoTracking().Where(e => e.PartyId == id).ToListAsync()).OrderByDescending(e => e.Date).ThenByDescending(e => e.CreatedAtUtc).ToList();
        return View((await OwnAsync()).First(d => d.Party.Id == id));
    }

    [HttpPost, HasPermission(Modules2.Khata, "Add")]
    public async Task<IActionResult> AddDoctor(string? name, string? phone)
    {
        name = name?.Trim(); phone = phone?.Replace(" ", "");
        if (string.IsNullOrEmpty(name) || name.Length > 80 || phone?.Length > 15) { TempData["Err"] = "Val.Invalid"; return RedirectToAction(nameof(Index)); }
        if (await ledger.IsRegisteredDoctorAsync(me.TenantId, name, phone)) { TempData["Err"] = "Vd.Registered.NoAdd"; return RedirectToAction(nameof(Index)); }
        var party = new KhataParty { Name = name, Phone = phone, Kind = PartyKind.Doctor };
        db.KhataParties.Add(party); await db.SaveChangesAsync();
        return RedirectToAction(nameof(Own), new { id = party.Id });
    }

    /// <summary>A bill, a payment, or both at once.</summary>
    [HttpPost, HasPermission(Modules2.Khata, "Add")]
    public async Task<IActionResult> Add(Guid id, decimal bill, decimal paid, DateTime? date, string? note)
    {
        var party = await db.KhataParties.FirstOrDefaultAsync(p => p.Id == id && p.Kind == PartyKind.Doctor); if (party == null) return NotFound();
        if (await ledger.IsRegisteredDoctorAsync(me.TenantId, party.Name, party.Phone)) { TempData["Err"] = "Vd.Registered.NoAdd"; return RedirectToAction(nameof(Own), new { id }); }
        if (bill < 0 || paid < 0 || bill > 10_000_000 || paid > 10_000_000 || bill + paid == 0) { TempData["Err"] = "Khata.BadAmount"; return RedirectToAction(nameof(Own), new { id }); }
        var on = date ?? IndiaTime.Now.Date; var text = note?.Trim() is { Length: > 0 } n ? n[..Math.Min(n.Length, 200)] : null;
        if (bill > 0) db.KhataEntries.Add(new KhataEntry { PartyId = id, Gave = false, Amount = bill, Date = on, Note = text });
        if (paid > 0) db.KhataEntries.Add(new KhataEntry { PartyId = id, Gave = true, Amount = paid, Date = on, Note = text });
        await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved";
        return RedirectToAction(nameof(Own), new { id });
    }
}
