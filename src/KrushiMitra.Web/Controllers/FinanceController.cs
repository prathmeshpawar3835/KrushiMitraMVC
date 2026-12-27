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

public class TxVm
{
    public DateTime Date { get; set; } = DateTime.Today; public TransactionType Type { get; set; } = TransactionType.Expense; public ExpenseCategory Category { get; set; } = ExpenseCategory.Other;
    [Range(0.01, 1e10)] public decimal Amount { get; set; } public decimal? PaidAmount { get; set; } public PaymentMode Mode { get; set; } public Guid? CropId { get; set; } public string? Description { get; set; }
}
public class SyncExpenseDto { public string? ClientRequestId { get; set; } public DateTime Date { get; set; } public ExpenseCategory Category { get; set; } public decimal Amount { get; set; } public decimal? PaidAmount { get; set; } public string? Description { get; set; } }

[Authorize]
public class FinanceController(AppDbContext db) : Controller
{
    [HasPermission(Modules.Finance, "View")]
    public async Task<IActionResult> Index(DateTime? from, DateTime? to, ExpenseCategory? category)
    {
        var q = db.FinanceTransactions.AsNoTracking().AsQueryable();
        if (from != null) q = q.Where(t => t.Date >= from); if (to != null) q = q.Where(t => t.Date <= to); if (category != null) q = q.Where(t => t.Category == category);
        ViewBag.Category = category; ViewBag.From = from; ViewBag.To = to;
        // totals and charts need every row, but only the figures; the table reads one page of whole rows
        ViewBag.All = await q.Select(t => new FinanceTransaction { Type = t.Type, Category = t.Category, Amount = t.Amount, PaidAmount = t.PaidAmount, Date = t.Date }).ToListAsync();
        return View(await q.OrderByDescending(t => t.Date).ThenByDescending(t => t.CreatedAtUtc).PageAsync(HttpContext));
    }

    async Task Lists() => ViewBag.Crops = await db.Crops.AsNoTracking().Include(c => c.CropMaster).Where(c => c.IsActive).ToListAsync();

    [HasPermission(Modules.Finance, "Add")] public async Task<IActionResult> Create() { await Lists(); return View(new TxVm()); }

    [HttpPost, HasPermission(Modules.Finance, "Add")]
    public async Task<IActionResult> Create(TxVm m)
    {
        if (m.CropId != null && !await this.CropOkAsync(db, m.CropId.Value)) ModelState.AddModelError(nameof(m.CropId), "Crop");
        if (m.PaidAmount > m.Amount) ModelState.AddModelError(nameof(m.PaidAmount), "Paid > Amount");
        if (!ModelState.IsValid) { await Lists(); return View(m); }
        if (m.CropId is { } picked) m.CropId = await ReadyLists.UseCropAsync(db, picked);
        db.FinanceTransactions.Add(new FinanceTransaction { Date = m.Date, Type = m.Type, Category = m.Type == TransactionType.Expense ? m.Category : null, Amount = m.Amount, PaidAmount = m.PaidAmount ?? m.Amount, Mode = m.Mode, CropId = m.CropId, Description = m.Description });
        await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }

    // ---- fast billing: big buttons, then straight back for the next one ----
    [HasPermission(Modules.Finance, "Add")] public IActionResult Quick() => View(new TxVm());

    [HttpPost, HasPermission(Modules.Finance, "Add")]
    public async Task<IActionResult> Quick(TxVm m)
    {
        var result = await Create(m);
        return result is RedirectToActionResult ? RedirectToAction(nameof(Quick)) : result;
    }

    [HttpPost, HasPermission(Modules.Finance, "Delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var t = await db.FinanceTransactions.FindAsync(id); if (t == null) return NotFound();
        if (t.Source != TransactionSource.Manual) return BadRequest("Delete the source record instead"); // keeps ledger consistent with spray/purchase
        db.FinanceTransactions.Remove(t); await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }
}

[ApiController, Authorize, Route("api/sync")]
public class SyncController(AppDbContext db) : ControllerBase
{
    /// <summary>Idempotent offline expense sync: same ClientRequestId never creates a second row.</summary>
    [HttpPost("expense"), HasPermission(Modules.Finance, "Add")]
    public async Task<IActionResult> Expense([FromBody] SyncExpenseDto d)
    {
        if (string.IsNullOrWhiteSpace(d.ClientRequestId) || d.Amount <= 0 || d.Amount > 10000000000m || (d.PaidAmount ?? d.Amount) > d.Amount) return BadRequest();
        if (await db.FinanceTransactions.AnyAsync(t => t.ClientRequestId == d.ClientRequestId)) return Conflict(new { status = "duplicate" });
        db.FinanceTransactions.Add(new FinanceTransaction { ClientRequestId = d.ClientRequestId, Date = d.Date == default ? DateTime.Today : d.Date, Type = TransactionType.Expense, Category = d.Category, Amount = d.Amount, PaidAmount = d.PaidAmount ?? d.Amount, Description = d.Description });
        await db.SaveChangesAsync();
        return Ok(new { status = "created" });
    }
}
