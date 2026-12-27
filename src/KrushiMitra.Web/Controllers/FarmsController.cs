using System.ComponentModel.DataAnnotations;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public class FarmVm
{
    public Guid? Id { get; set; } [Required, StringLength(120)] public string Name { get; set; } = ""; public string? SurveyNumber { get; set; }
    public string? Village { get; set; } public string? Taluka { get; set; } public string? District { get; set; }
    public LandOwnership Ownership { get; set; } [Range(0.01, 100000)] public decimal AreaAcres { get; set; }
    public string? SoilType { get; set; } public string? IrrigationSource { get; set; } [Range(0, 1e9)] public decimal AnnualBudget { get; set; }
}
public class PlotVm { public Guid FarmId { get; set; } [Required] public string Name { get; set; } = ""; [Range(0.01, 100000)] public decimal AreaAcres { get; set; } public string? SoilType { get; set; } }

[Authorize]
public class FarmsController(AppDbContext db, KrushiMitra.Web.Services.PlanService plans, KrushiMitra.Application.Abstractions.ICurrentUser me) : Controller
{
    [HasPermission(Modules.Farms, "View")]
    public async Task<IActionResult> Index() => View(await db.Farms.AsNoTracking().Include(f => f.Plots).OrderBy(f => f.Name).ToListAsync());

    [HasPermission(Modules.Farms, "Add")] public IActionResult Create() => View("Form", new FarmVm { AreaAcres = 1 });

    [HttpPost, HasPermission(Modules.Farms, "Add")]
    public async Task<IActionResult> Create(FarmVm m)
    {
        if (!ModelState.IsValid) return View("Form", m);
        if (await FarmLimitReachedAsync()) { ModelState.AddModelError("", "Your plan allows only " + (await plans.GetPlanAsync(me.TenantId))!.MaxFarms + " farm(s). Upgrade to add more."); return View("Form", m); }
        var f = new Farm { Name = m.Name, SurveyNumber = m.SurveyNumber, Village = m.Village, Taluka = m.Taluka, District = m.District, Ownership = m.Ownership, AreaAcres = m.AreaAcres, SoilType = m.SoilType, IrrigationSource = m.IrrigationSource, AnnualBudget = m.AnnualBudget };
        f.Plots.Add(new Plot { Name = "Plot 1", AreaAcres = m.AreaAcres, SoilType = m.SoilType });
        db.Farms.Add(f); await db.SaveChangesAsync();
        TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }

    [HasPermission(Modules.Farms, "Edit")]
    public async Task<IActionResult> Edit(Guid id)
    {
        var f = await db.Farms.FindAsync(id); if (f == null) return NotFound(); // tenant filter => other tenants' ids 404 (no IDOR)
        return View("Form", new FarmVm { Id = f.Id, Name = f.Name, SurveyNumber = f.SurveyNumber, Village = f.Village, Taluka = f.Taluka, District = f.District, Ownership = f.Ownership, AreaAcres = f.AreaAcres, SoilType = f.SoilType, IrrigationSource = f.IrrigationSource, AnnualBudget = f.AnnualBudget });
    }

    [HttpPost, HasPermission(Modules.Farms, "Edit")]
    public async Task<IActionResult> Edit(Guid id, FarmVm m)
    {
        if (!ModelState.IsValid) return View("Form", m);
        if (await FarmLimitReachedAsync()) { ModelState.AddModelError("", "Your plan allows only " + (await plans.GetPlanAsync(me.TenantId))!.MaxFarms + " farm(s). Upgrade to add more."); return View("Form", m); }
        var f = await db.Farms.FindAsync(id); if (f == null) return NotFound();
        f.Name = m.Name; f.SurveyNumber = m.SurveyNumber; f.Village = m.Village; f.Taluka = m.Taluka; f.District = m.District; f.Ownership = m.Ownership; f.AreaAcres = m.AreaAcres; f.SoilType = m.SoilType; f.IrrigationSource = m.IrrigationSource; f.AnnualBudget = m.AnnualBudget;
        await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }

    [HttpPost, HasPermission(Modules.Farms, "Delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var f = await db.Farms.FindAsync(id); if (f == null) return NotFound();
        db.Farms.Remove(f); await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }

    [HasPermission(Modules.Plots, "Add")] public IActionResult AddPlot(Guid id) => View(new PlotVm { FarmId = id, AreaAcres = 1 });

    [HttpPost, HasPermission(Modules.Plots, "Add")]
    public async Task<IActionResult> AddPlot(PlotVm m)
    {
        if (!ModelState.IsValid) return View(m);
        if (!await db.Farms.AnyAsync(f => f.Id == m.FarmId)) return NotFound();
        if (await PlotLimitReachedAsync()) { ModelState.AddModelError("", "Your plan allows only " + (await plans.GetPlanAsync(me.TenantId))!.MaxPlots + " plot(s). Upgrade to add more."); return View(m); }
        db.Plots.Add(new Plot { FarmId = m.FarmId, Name = m.Name, AreaAcres = m.AreaAcres, SoilType = m.SoilType });
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }

    async Task<bool> FarmLimitReachedAsync() { if (me.IsSuperAdmin) return false; var p = await plans.GetPlanAsync(me.TenantId); return p != null && await db.Farms.CountAsync() >= p.MaxFarms; }
    async Task<bool> PlotLimitReachedAsync() { if (me.IsSuperAdmin) return false; var p = await plans.GetPlanAsync(me.TenantId); return p != null && await db.Plots.CountAsync() >= p.MaxPlots; }
}
