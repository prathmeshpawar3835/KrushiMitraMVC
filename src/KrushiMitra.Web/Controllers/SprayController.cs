using System.ComponentModel.DataAnnotations;
using KrushiMitra.Application.Calculators;
using KrushiMitra.Application.Services;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public class SprayVm
{
    [Required] public Guid CropId { get; set; } public DateTime SprayDate { get; set; } = DateTime.Today;
    public string? PestOrDisease { get; set; } public string? Reason { get; set; }
    [Range(0.01, 100000)] public decimal AreaAcres { get; set; } = 1; [Range(0, 1e7)] public decimal WaterLiters { get; set; }
    [Range(0, 1e9)] public decimal LabourCost { get; set; } [Range(0, 1e9)] public decimal EquipmentCost { get; set; } [Range(0, 1e9)] public decimal TransportCost { get; set; }
    public Guid? InventoryItemId { get; set; } [Range(0, 1e9)] public decimal Quantity { get; set; } public string? Dosage { get; set; }
    public string? Weather { get; set; } public string? Observations { get; set; } public DateTime? NextSprayDate { get; set; }
    public string? ClientRequestId { get; set; }
}

[Authorize]
public class SprayController(AppDbContext db, SprayService spray) : Controller
{
    [HasPermission(Modules.Spray, "View")]
    public async Task<IActionResult> Index() => View(await db.SprayRecords.AsNoTracking().Include(s => s.Crop).ThenInclude(c => c!.CropMaster).Include(s => s.Items).ThenInclude(i => i.InventoryItem).OrderByDescending(s => s.SprayDate).Take(200).ToListAsync());

    async Task Lists()
    {
        ViewBag.Crops = await db.Crops.AsNoTracking().Include(c => c.CropMaster).Include(c => c.Plot).Where(c => c.IsActive).ToListAsync();
        ViewBag.Items = await db.InventoryItems.AsNoTracking().Where(i => i.Category == InventoryCategory.AgriProduct).OrderBy(i => i.Name).ToListAsync();
    }

    [HasPermission(Modules.Spray, "Add")] public async Task<IActionResult> Create() { await Lists(); return View(new SprayVm { ClientRequestId = Guid.NewGuid().ToString() }); }

    [HttpPost, HasPermission(Modules.Spray, "Add")]
    public async Task<IActionResult> Create(SprayVm m)
    {
        if (!await this.CropOkAsync(db, m.CropId)) ModelState.AddModelError(nameof(m.CropId), "Crop");
        if (m.InventoryItemId != null && !await db.InventoryItems.AnyAsync(i => i.Id == m.InventoryItemId) && !ReadyLists.IsReadyProduct(m.InventoryItemId.Value, InventoryCategory.AgriProduct)) ModelState.AddModelError(nameof(m.InventoryItemId), "Product");
        if (!ModelState.IsValid) { await Lists(); return View(m); }
        m.CropId = await ReadyLists.UseCropAsync(db, m.CropId);
        var rec = new SprayRecord { CropId = m.CropId, SprayDate = m.SprayDate, PestOrDisease = m.PestOrDisease, Reason = m.Reason, AreaAcres = m.AreaAcres, WaterLiters = m.WaterLiters, LabourCost = m.LabourCost, EquipmentCost = m.EquipmentCost, TransportCost = m.TransportCost, Weather = m.Weather, Observations = m.Observations, NextSprayDate = m.NextSprayDate, ClientRequestId = m.ClientRequestId };
        // a ready product the user has never stocked is noted on the record; there is no stock to take from
        var unstocked = m.InventoryItemId is { } chosen ? await ReadyLists.UnstockedAsync(db, chosen, InventoryCategory.AgriProduct) : null;
        if (unstocked != null) rec.Items.Add(new SprayItem { SprayRecordId = rec.Id, InventoryItemId = unstocked.Id, Quantity = m.Quantity, Dosage = m.Dosage });
        var lines = unstocked == null && m.InventoryItemId is { } id && m.Quantity > 0 ? new[] { new SprayLine { InventoryItemId = id, Quantity = m.Quantity, Dosage = m.Dosage } } : Array.Empty<SprayLine>();
        try { await spray.RecordAsync(rec, lines); }
        catch (InsufficientStockException) { ModelState.AddModelError(nameof(m.Quantity), "Spray.StockShort"); await Lists(); return View(m); }
        TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }
}
