using System.ComponentModel.DataAnnotations;
using KrushiMitra.Application.Abstractions;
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

public class VisitVm
{
    public Guid VetId { get; set; }
    public Species Animal { get; set; } = Species.Cow;
    [Required(ErrorMessage = "Val.Required"), StringLength(300)] public string Problem { get; set; } = "";
    [Required(ErrorMessage = "Val.Required"), RegularExpression(@"^\+?[0-9 ]{10,15}$", ErrorMessage = "Val.Invalid")] public string Phone { get; set; } = "";
    public DateTime PreferredDate { get; set; } = IndiaTime.Now.Date;
    public List<IFormFile>? Photo { get; set; }
}

/// <summary>Visit requests between a farmer and a vet in the same taluka. Each side can only touch its own side.</summary>
[Authorize]
public class VisitsController(AppDbContext db, ICurrentUser me, VetDirectory directory, VisitNotifier notify, IStringLocalizer<SharedResource> L, VetLedger ledger) : Controller
{
    const int MaxOpenPerVet = 3;
    async Task<VetProfile?> NearbyVet(Guid id) => (await directory.NearbyAsync()).Vets.FirstOrDefault(v => v.Id == id);
    static bool Open(VisitStatus s) => s is VisitStatus.Requested or VisitStatus.Accepted;

    [HasPermission(Modules2.Vets, "View")]
    public async Task<IActionResult> New(Guid id)
    {
        var vet = await NearbyVet(id); if (vet == null) return NotFound();
        ViewBag.Vet = vet;
        var phone = await db.Users.Where(u => u.Id == me.UserId).Select(u => u.PhoneNumber).FirstOrDefaultAsync();
        return View(new VisitVm { VetId = id, Phone = phone ?? "" });
    }

    [HttpPost, HasPermission(Modules2.Vets, "View")]
    [RequestSizeLimit(21_000_000)]
    public async Task<IActionResult> New(VisitVm m)
    {
        var vet = await NearbyVet(m.VetId); if (vet == null) return NotFound(); // only an approved vet of this taluka
        if (m.PreferredDate.Date < IndiaTime.Now.Date || m.PreferredDate.Date > IndiaTime.Now.Date.AddDays(60)) ModelState.AddModelError(nameof(m.PreferredDate), "Val.Invalid");
        if (await db.VetVisits.CountAsync(v => v.VetTenantId == vet.TenantId && (v.Status == VisitStatus.Requested || v.Status == VisitStatus.Accepted)) >= MaxOpenPerVet) ModelState.AddModelError("", "Vw.TooMany");
        var photos = await VetLedger.ReadPhotosAsync(Guid.Empty, m.Photo);
        if (photos == null) ModelState.AddModelError(nameof(m.Photo), "Vc.BadPhoto");
        if (!ModelState.IsValid) { ViewBag.Vet = vet; return View(m); }
        var u = await db.Users.AsNoTracking().FirstAsync(x => x.Id == me.UserId);
        var visit = new VetVisit { VetTenantId = vet.TenantId, VetName = vet.Name, FarmerName = u.FullName, FarmerPhone = m.Phone.Trim(), Village = u.Village, Animal = m.Animal, Problem = m.Problem.Trim(), PreferredDate = m.PreferredDate.Date };
        foreach (var p in photos!) { p.VisitId = visit.Id; db.VetVisitPhotos.Add(p); }
        db.VetVisits.Add(visit); await db.SaveChangesAsync();
        await notify.NotifyAsync(vet.TenantId, $"visit:{visit.Id}:new", "Vw.NewRequest", $"{visit.FarmerName}, {visit.Village} · {L.E(visit.Animal)} · {visit.Problem} · {visit.PreferredDate:dd-MM-yyyy} · {visit.FarmerPhone}");
        TempData["VisitSms"] = vet.Phone; TempData["VisitText"] = $"{visit.FarmerName} ({visit.Village}): {L.E(visit.Animal)} - {visit.Problem}. {visit.PreferredDate:dd-MM-yyyy}. {visit.FarmerPhone}";
        return RedirectToAction(nameof(Mine));
    }

    [HasPermission(Modules2.Vets, "View")]
    public async Task<IActionResult> Mine()
    {
        ViewBag.Photos = (await db.VetVisitPhotos.AsNoTracking().Select(p => p.VisitId).ToListAsync()).CountBy(x => x).ToDictionary(x => x.Key, x => x.Value);
        return View(await db.VetVisits.AsNoTracking().OrderByDescending(v => v.CreatedAtUtc).PageAsync(HttpContext));
    }

    /// <summary>Photos of a visit request (the farmer who sent them and the vet they were sent to) or of a bill
    /// (the vet who wrote it and the farmer it was written for). <paramref name="n"/> picks one of them.</summary>
    [HasPermission(Modules2.Vets, "View")]
    public async Task<IActionResult> Photo(Guid id, int n = 0)
    {
        var allowed = await db.VetVisits.IgnoreQueryFilters().AnyAsync(x => x.Id == id && !x.IsDeleted && (x.TenantId == me.TenantId || x.VetTenantId == me.TenantId))
            || await db.VetCases.AnyAsync(x => x.Id == id) || await db.VetMedicines.AnyAsync(x => x.Id == id)
            || (await ledger.ForFarmerAsync(me.TenantId)).Any(a => a.Bills.Any(b => b.Case.Id == id));
        if (!allowed) return NotFound();
        var p = await db.VetVisitPhotos.IgnoreQueryFilters().AsNoTracking().Where(x => x.VisitId == id && !x.IsDeleted).OrderBy(x => x.Id).Skip(Math.Max(0, n)).FirstOrDefaultAsync(); if (p == null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff"; return File(p.Data, p.ContentType);
    }

    [HttpPost, HasPermission(Modules2.Vets, "View")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var v = await db.VetVisits.FirstOrDefaultAsync(x => x.Id == id); if (v == null) return NotFound(); // tenant filter: own requests only
        if (!Open(v.Status)) return BadRequest();
        v.Status = VisitStatus.Cancelled; await db.SaveChangesAsync();
        await notify.NotifyAsync(v.VetTenantId, $"visit:{v.Id}:cancel", "Vw.Cancelled", $"{v.FarmerName}, {v.Village} · {v.PreferredDate:dd-MM-yyyy}");
        return RedirectToAction(nameof(Mine));
    }

    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Inbox()
    {
        var mine = await db.VetVisits.IgnoreQueryFilters().Where(v => !v.IsDeleted && v.VetTenantId == me.TenantId).Select(v => v.Id).ToListAsync();
        ViewBag.Photos = (await db.VetVisitPhotos.IgnoreQueryFilters().Where(p => !p.IsDeleted && mine.Contains(p.VisitId)).Select(p => p.VisitId).ToListAsync()).CountBy(x => x).ToDictionary(x => x.Key, x => x.Value);
        return View(await db.VetVisits.IgnoreQueryFilters().AsNoTracking().Where(v => !v.IsDeleted && v.VetTenantId == me.TenantId).OrderBy(v => v.Status).ThenBy(v => v.PreferredDate).ThenByDescending(v => v.CreatedAtUtc).PageAsync(HttpContext));
    }

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Respond(Guid id, bool accept, string? reply)
    {
        var v = await db.VetVisits.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && x.VetTenantId == me.TenantId); if (v == null) return NotFound();
        if (!Open(v.Status)) return BadRequest();
        v.Status = accept ? VisitStatus.Accepted : VisitStatus.Rejected;
        v.Reply = string.IsNullOrWhiteSpace(reply) ? null : reply.Trim()[..Math.Min(reply.Trim().Length, 200)];
        await db.SaveChangesAsync();
        var phone = await db.VetProfiles.Select(p => p.Phone).FirstOrDefaultAsync();
        await notify.NotifyAsync(v.TenantId, $"visit:{v.Id}:{v.Status}", accept ? "Vw.Accepted" : "Vw.Rejected", $"{v.VetName} · {v.PreferredDate:dd-MM-yyyy}{(v.Reply == null ? "" : " · " + v.Reply)} · {phone}");
        return RedirectToAction(nameof(Inbox));
    }
}
