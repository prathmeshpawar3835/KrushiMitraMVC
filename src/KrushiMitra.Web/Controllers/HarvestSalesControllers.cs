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

public class HarvestVm { public DateTime Date { get; set; } = DateTime.Today; [Required] public Guid CropId { get; set; } [Range(0.01, 1e9)] public decimal QuantityKg { get; set; } [Range(0, 1e9)] public decimal DamagedKg { get; set; } [Range(0, 1e9)] public decimal WastageKg { get; set; } public string? Grade { get; set; } [Range(0, 1e9)] public decimal LabourCost { get; set; } public string? BatchNumber { get; set; } }
public class SaleVm { public DateTime Date { get; set; } = DateTime.Today; [Required] public Guid CropId { get; set; } public SaleChannel Channel { get; set; } public string? BuyerName { get; set; } [Range(0.01, 1e9)] public decimal QuantityKg { get; set; } [Range(0.01, 1e9)] public decimal RatePerKg { get; set; } [Range(0, 1e9)] public decimal Commission { get; set; } [Range(0, 1e9)] public decimal Transport { get; set; } [Range(0, 1e9)] public decimal Packaging { get; set; } [Range(0, 1e9)] public decimal PaidAmount { get; set; } }

[Authorize]
public class HarvestController(AppDbContext db) : Controller
{
    [HasPermission(Modules.Harvest, "View")]
    public async Task<IActionResult> Index() => View(await db.HarvestRecords.AsNoTracking().Include(h => h.Crop).ThenInclude(c => c!.CropMaster).Include(h => h.Crop!.Plot).OrderByDescending(h => h.Date).ToListAsync());

    async Task Lists() => ViewBag.Crops = await db.Crops.AsNoTracking().Include(c => c.CropMaster).ToListAsync();
    [HasPermission(Modules.Harvest, "Add")] public async Task<IActionResult> Create() { await Lists(); return View(new HarvestVm()); }

    [HttpPost, HasPermission(Modules.Harvest, "Add")]
    public async Task<IActionResult> Create(HarvestVm m)
    {
        if (!await this.CropOkAsync(db, m.CropId)) ModelState.AddModelError(nameof(m.CropId), "Crop");
        if (m.DamagedKg + m.WastageKg > m.QuantityKg) ModelState.AddModelError(nameof(m.DamagedKg), "Damaged + wastage exceeds harvest");
        if (!ModelState.IsValid) { await Lists(); return View(m); }
        m.CropId = await ReadyLists.UseCropAsync(db, m.CropId);
        var h = new HarvestRecord { Date = m.Date, CropId = m.CropId, QuantityKg = m.QuantityKg, DamagedKg = m.DamagedKg, WastageKg = m.WastageKg, Grade = m.Grade, LabourCost = m.LabourCost, BatchNumber = m.BatchNumber };
        db.HarvestRecords.Add(h);
        if (m.LabourCost > 0) db.FinanceTransactions.Add(new FinanceTransaction { Date = m.Date, Type = TransactionType.Expense, Category = ExpenseCategory.Harvesting, Amount = m.LabourCost, PaidAmount = m.LabourCost, CropId = m.CropId, Source = TransactionSource.Harvest, SourceId = h.Id, Description = "Harvest labour" });
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }
}

[Authorize]
public class SalesController(AppDbContext db) : Controller
{
    [HasPermission(Modules.Sales, "View")]
    public async Task<IActionResult> Index() => View(await db.SaleRecords.AsNoTracking().OrderByDescending(s => s.Date).ToListAsync());

    async Task Lists() => ViewBag.Crops = await db.Crops.AsNoTracking().Include(c => c.CropMaster).ToListAsync();
    [HasPermission(Modules.Sales, "Add")] public async Task<IActionResult> Create() { await Lists(); return View(new SaleVm()); }

    [HttpPost, HasPermission(Modules.Sales, "Add")]
    public async Task<IActionResult> Create(SaleVm m)
    {
        if (!await this.CropOkAsync(db, m.CropId)) ModelState.AddModelError(nameof(m.CropId), "Crop");
        if (!ModelState.IsValid) { await Lists(); return View(m); }
        m.CropId = await ReadyLists.UseCropAsync(db, m.CropId);
        var s = new SaleRecord { Date = m.Date, CropId = m.CropId, Channel = m.Channel, BuyerName = m.BuyerName, QuantityKg = m.QuantityKg, RatePerKg = m.RatePerKg, Commission = m.Commission, Transport = m.Transport, Packaging = m.Packaging, PaidAmount = m.PaidAmount };
        var count = await db.SaleRecords.IgnoreQueryFilters().CountAsync(x => x.TenantId == s.TenantId || true) + 1; // number is cosmetic; uniqueness not relied on
        s.InvoiceNumber = $"KM-{DateTime.Today:yyyyMM}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
        db.SaleRecords.Add(s);
        db.FinanceTransactions.Add(new FinanceTransaction { Date = m.Date, Type = TransactionType.Income, Amount = s.NetAmount, PaidAmount = Math.Min(m.PaidAmount, s.NetAmount), CropId = m.CropId, Source = TransactionSource.Sale, SourceId = s.Id, Description = $"Sale {s.InvoiceNumber} {m.BuyerName}" });
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }
}
