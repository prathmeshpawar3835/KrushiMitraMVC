using System.ComponentModel.DataAnnotations;
using KrushiMitra.Application.Services;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public class ItemVm { [Required] public string Name { get; set; } = ""; public InventoryCategory Category { get; set; } [Required] public string Unit { get; set; } = "kg"; public string? Manufacturer { get; set; } public string? ActiveIngredient { get; set; } [Range(0, 1e9)] public decimal MinStock { get; set; } }
public class StockInVm { public Guid ItemId { get; set; } [Range(0.001, 1e9)] public decimal Quantity { get; set; } [Range(0, 1e9)] public decimal UnitCost { get; set; } public string? BatchNumber { get; set; } public DateTime? ExpiryDate { get; set; } public decimal PaidAmount { get; set; } public bool PaidInFull { get; set; } = true; }

[Authorize]
public class InventoryController(AppDbContext db, InventoryService inv, FinanceService fin) : Controller
{
    [HasPermission(Modules.Inventory, "View")]
    public async Task<IActionResult> Index() => View(await db.InventoryItems.AsNoTracking().OrderBy(i => i.Name).ToListAsync());

    [HasPermission(Modules.Inventory, "Add")] public IActionResult Create() => View(new ItemVm());

    [HttpPost, HasPermission(Modules.Inventory, "Add")]
    public async Task<IActionResult> Create(ItemVm m)
    {
        if (!ModelState.IsValid) return View(m);
        db.InventoryItems.Add(new InventoryItem { Name = m.Name, Category = m.Category, Unit = m.Unit, Manufacturer = m.Manufacturer, ActiveIngredient = m.ActiveIngredient, MinStock = m.MinStock });
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }

    [HasPermission(Modules.Inventory, "Add")]
    public async Task<IActionResult> StockIn(Guid id) { var i = await db.InventoryItems.FindAsync(id); if (i == null) return NotFound(); ViewBag.Item = i; return View(new StockInVm { ItemId = id }); }

    [HttpPost, HasPermission(Modules.Inventory, "Add")]
    public async Task<IActionResult> StockIn(StockInVm m)
    {
        var item = await db.InventoryItems.FindAsync(m.ItemId); if (item == null) return NotFound();
        if (!ModelState.IsValid) { ViewBag.Item = item; return View(m); }
        var mv = await inv.InwardAsync(m.ItemId, m.Quantity, m.UnitCost, m.BatchNumber, m.ExpiryDate, null, "Purchase");
        var total = m.Quantity * m.UnitCost;
        // Purchase is the ONE place product cost is expensed; spray/fertilizer consumption only moves stock.
        await fin.PostExpenseAsync(TransactionSource.Purchase, mv.Id, item.Category == InventoryCategory.Fertilizer ? ExpenseCategory.Fertilizers : ExpenseCategory.AgriProducts, total, DateTime.Today, null, null, $"Purchase: {item.Name}", m.PaidInFull ? total : m.PaidAmount);
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }
}
