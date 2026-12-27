using System.ComponentModel.DataAnnotations;
using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public class VetVm
{
    [Required(ErrorMessage = "Val.Required"), StringLength(80)] public string Name { get; set; } = "";
    [Required(ErrorMessage = "Val.Required"), RegularExpression(@"^\+?[0-9 ]{10,15}$", ErrorMessage = "Val.Invalid")] public string Phone { get; set; } = "";
    [Required(ErrorMessage = "Val.Required"), StringLength(100)] public string Qualification { get; set; } = "";
    [Required(ErrorMessage = "Val.Required"), StringLength(60)] public string RegistrationNumber { get; set; } = "";
    [StringLength(120)] public string? ClinicName { get; set; }
    [StringLength(200)] public string? Address { get; set; }
    [Required(ErrorMessage = "Val.Required"), StringLength(60)] public string Village { get; set; } = "";
    [Required(ErrorMessage = "Val.Required"), StringLength(60)] public string Taluka { get; set; } = "";
    [Required(ErrorMessage = "Val.Required"), StringLength(60)] public string District { get; set; } = "";
    [StringLength(300)] public string? Services { get; set; }
    [StringLength(80)] public string? Timings { get; set; }
    [Range(0, 100000, ErrorMessage = "Val.Invalid")] public decimal VisitFee { get; set; }
    public bool HomeVisit { get; set; }
    public bool IsListed { get; set; }
    [StringLength(100), RegularExpression(Upi.IdPattern, ErrorMessage = "Val.Invalid")] public string? UpiId { get; set; }
}

[Authorize]
public class VetsController(AppDbContext db, ICurrentUser me, VetDirectory directory, UserManager<AppUser> users) : Controller
{
    [HasPermission(Modules2.Vets, "View")]
    public async Task<IActionResult> Index(string? scope) => View(await directory.NearbyAsync(scope == "village"));

    [HttpPost, HasPermission(Modules2.Vets, "View")]
    public async Task<IActionResult> SetLocation(string? village, string? taluka, string? district)
    {
        static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim()[..Math.Min(s.Trim().Length, 60)];
        var u = await users.FindByIdAsync(me.UserId.ToString()!); if (u == null) return NotFound();
        u.Village = Clean(village); u.Taluka = Clean(taluka); u.District = Clean(district); await users.UpdateAsync(u);
        TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }

    /// <summary>The vet's own home screen: approval status and udhari vahi totals.</summary>
    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Home()
    {
        var balances = (await db.KhataEntries.AsNoTracking().Select(e => new { e.PartyId, e.Gave, e.Amount }).ToListAsync()).GroupBy(e => e.PartyId).Select(g => g.Sum(e => e.Gave ? e.Amount : -e.Amount)).ToList();
        ViewBag.Receive = balances.Where(b => b > 0).Sum(); ViewBag.Pay = -balances.Where(b => b < 0).Sum();
        ViewBag.Parties = await db.KhataParties.CountAsync();
        var today = IndiaTime.Now.Date;
        ViewBag.Today = await VetWorkController.TotalsAsync(db, today, today.AddDays(1));
        ViewBag.Month = await VetWorkController.TotalsAsync(db, new DateTime(today.Year, today.Month, 1), today.AddDays(1));
        ViewBag.Waiting = await db.VetVisits.IgnoreQueryFilters().CountAsync(v => !v.IsDeleted && v.VetTenantId == me.TenantId && v.Status == VisitStatus.Requested);
        var from = new DateTime(today.Year, today.Month, 1).AddMonths(-5);
        var cases = await db.VetCases.AsNoTracking().Where(c => c.Date >= from).Select(c => new { c.Date, c.Disease, c.Total, c.Paid }).ToListAsync();
        ViewBag.Trend = KrushiMitra.Web.Services.ChartData.SixMonths(cases, c => c.Date, c => c.Total, c => c.Paid, today);
        ViewBag.Diseases = cases.GroupBy(c => c.Disease.Trim(), StringComparer.OrdinalIgnoreCase).Select(g => (g.Key, (decimal)g.Count())).ToList();
        return View(await db.VetProfiles.AsNoTracking().FirstOrDefaultAsync());
    }

    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Profile()
    {
        var p = await db.VetProfiles.AsNoTracking().FirstOrDefaultAsync();
        if (p != null) return View(new VetVm { UpiId = await Upi.IdAsync(db, me.TenantId), Name = p.Name, Phone = p.Phone, Qualification = p.Qualification, RegistrationNumber = p.RegistrationNumber, ClinicName = p.ClinicName, Address = p.Address, Village = p.Village, Taluka = p.Taluka, District = p.District, Services = p.Services, Timings = p.Timings, VisitFee = p.VisitFee, HomeVisit = p.HomeVisit, IsListed = p.IsListed });
        var u = await users.FindByIdAsync(me.UserId.ToString()!);
        var clinic = await db.Tenants.Where(t => t.Id == me.TenantId).Select(t => t.Name).FirstOrDefaultAsync();
        return View(new VetVm { Name = u?.FullName ?? "", Phone = u?.PhoneNumber ?? "", Village = u?.Village ?? "", Taluka = u?.Taluka ?? "", District = u?.District ?? "", ClinicName = clinic == u?.FullName ? null : clinic });
    }

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Profile(VetVm m)
    {
        if (!ModelState.IsValid) return View(m);
        var p = await db.VetProfiles.FirstOrDefaultAsync(); if (p == null) { p = new VetProfile(); db.VetProfiles.Add(p); }
        // what farmers trust (who this is and which number they call) must be checked again after a change
        if (p.Name != m.Name || p.Phone != m.Phone || p.Qualification != m.Qualification || p.RegistrationNumber != m.RegistrationNumber) p.IsVerified = false;
        p.Name = m.Name.Trim(); p.Phone = m.Phone.Trim(); p.Qualification = m.Qualification.Trim(); p.RegistrationNumber = m.RegistrationNumber.Trim();
        p.ClinicName = m.ClinicName; p.Address = m.Address; p.Village = m.Village.Trim(); p.Taluka = m.Taluka.Trim(); p.District = m.District.Trim();
        p.Services = m.Services; p.Timings = m.Timings; p.VisitFee = m.VisitFee; p.HomeVisit = m.HomeVisit; p.IsListed = m.IsListed;
        var key = Upi.Key(me.TenantId);
        var upi = await db.AppSettings.FirstOrDefaultAsync(s => s.Key == key);
        if (upi == null) db.AppSettings.Add(upi = new AppSetting { Key = key });
        upi.Value = m.UpiId?.Trim() ?? "";
        await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Home));
    }
}
