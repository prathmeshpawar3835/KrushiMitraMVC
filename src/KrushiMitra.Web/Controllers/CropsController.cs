using System.ComponentModel.DataAnnotations;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public class CropVm
{
    [Required] public Guid PlotId { get; set; } [Required] public Guid CropMasterId { get; set; } public string? Variety { get; set; } public string? Season { get; set; }
    public DateTime? SowingDate { get; set; } public DateTime? ExpectedHarvestDate { get; set; } public int? PlantCount { get; set; } [Range(0, 1e9)] public decimal ExpectedYieldKg { get; set; } public string GrowthStage { get; set; } = "Planned";
}

[Authorize]
public class CropsController(AppDbContext db) : Controller
{
    [HasPermission(Modules.Crops, "View")]
    public async Task<IActionResult> Index() => View(await db.Crops.AsNoTracking().Include(c => c.CropMaster).Include(c => c.Plot).ThenInclude(p => p!.Farm).OrderByDescending(c => c.IsActive).ThenBy(c => c.ExpectedHarvestDate).ToListAsync());

    async Task Lists() { ViewBag.Plots = await db.Plots.AsNoTracking().Include(p => p.Farm).OrderBy(p => p.Name).ToListAsync(); ViewBag.Masters = await db.CropMasters.AsNoTracking().OrderBy(c => c.NameEn).ToListAsync(); }

    [HasPermission(Modules.Crops, "Add")] public async Task<IActionResult> Create() { await Lists(); return View(new CropVm()); }

    [HttpPost, HasPermission(Modules.Crops, "Add")]
    public async Task<IActionResult> Create(CropVm m)
    {
        if (m.PlotId != Guid.Empty && !await db.Plots.AnyAsync(p => p.Id == m.PlotId)) ModelState.AddModelError(nameof(m.PlotId), "Plot");
        if (!ModelState.IsValid) { await Lists(); return View(m); }
        m.PlotId = await ReadyLists.UsePlotAsync(db, m.PlotId);
        db.Crops.Add(new Crop { PlotId = m.PlotId, CropMasterId = m.CropMasterId, Variety = m.Variety, Season = m.Season, SowingDate = m.SowingDate, ExpectedHarvestDate = m.ExpectedHarvestDate, PlantCount = m.PlantCount, ExpectedYieldKg = m.ExpectedYieldKg, GrowthStage = m.GrowthStage });
        await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }
}
