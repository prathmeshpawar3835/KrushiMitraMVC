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

// ---------- Diary ----------
public class DiaryVm { public DateTime Date { get; set; } = DateTime.Today; public ActivityType Type { get; set; } = ActivityType.Other; public Guid? CropId { get; set; } [Range(0, 1e9)] public decimal Cost { get; set; } public decimal? Quantity { get; set; } public string? Notes { get; set; } public string? ClientRequestId { get; set; } }

[Authorize]
public class DiaryController(AppDbContext db) : Controller
{
    [HasPermission(Modules.Diary, "View")]
    public async Task<IActionResult> Index(ActivityType? type) { var q = db.DiaryEntries.AsNoTracking().AsQueryable(); if (type != null) q = q.Where(d => d.Type == type); ViewBag.Type = type; return View(await q.OrderByDescending(d => d.Date).ThenByDescending(d => d.CreatedAtUtc).PageAsync(HttpContext)); }
    async Task Lists() => ViewBag.Crops = await db.Crops.AsNoTracking().Include(c => c.CropMaster).ToListAsync();
    [HasPermission(Modules.Diary, "Add")] public async Task<IActionResult> Create(Guid? copy)
    {
        await Lists(); var vm = new DiaryVm { ClientRequestId = Guid.NewGuid().ToString() };
        if (copy != null && await db.DiaryEntries.FindAsync(copy) is { } d) { vm.Type = d.Type; vm.CropId = d.CropId; vm.Cost = d.Cost; vm.Quantity = d.Quantity; vm.Notes = d.Notes; } // duplicate entry
        return View(vm);
    }
    [HttpPost, HasPermission(Modules.Diary, "Add")]
    public async Task<IActionResult> Create(DiaryVm m)
    {
        if (m.CropId != null && !await this.CropOkAsync(db, m.CropId.Value)) ModelState.AddModelError(nameof(m.CropId), "Crop");
        if (!ModelState.IsValid) { await Lists(); return View(m); }
        if (!string.IsNullOrEmpty(m.ClientRequestId) && await db.DiaryEntries.AnyAsync(d => d.ClientRequestId == m.ClientRequestId)) return RedirectToAction(nameof(Index));
        if (m.CropId is { } picked) m.CropId = await ReadyLists.UseCropAsync(db, picked);
        db.DiaryEntries.Add(new DiaryEntry { Date = m.Date, Type = m.Type, CropId = m.CropId, Cost = m.Cost, Quantity = m.Quantity, Notes = m.Notes, ClientRequestId = m.ClientRequestId });
        await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }
}

// ---------- Fertilizer ----------
public class FertVm { [Required] public Guid CropId { get; set; } public DateTime Date { get; set; } = DateTime.Today; public FertilizerKind Kind { get; set; } [Range(0.01, 1e5)] public decimal AreaAcres { get; set; } = 1; public Guid? InventoryItemId { get; set; } [Range(0, 1e9)] public decimal Quantity { get; set; } [Range(0, 1e9)] public decimal LabourCost { get; set; } public string? Notes { get; set; } }

[Authorize]
public class FertilizerController(AppDbContext db, FertilizerService svc) : Controller
{
    [HasPermission(Modules.Fertilizer, "View")]
    public async Task<IActionResult> Index() => View(await db.FertilizerRecords.AsNoTracking().Include(f => f.Items).OrderByDescending(f => f.Date).ThenByDescending(f => f.CreatedAtUtc).PageAsync(HttpContext));
    async Task Lists() { ViewBag.Crops = await db.Crops.AsNoTracking().Include(c => c.CropMaster).ToListAsync(); ViewBag.Items = await db.InventoryItems.AsNoTracking().Where(i => i.Category == InventoryCategory.Fertilizer).OrderBy(i => i.Name).ToListAsync(); }
    [HasPermission(Modules.Fertilizer, "Add")] public async Task<IActionResult> Create() { await Lists(); return View(new FertVm()); }
    [HttpPost, HasPermission(Modules.Fertilizer, "Add")]
    public async Task<IActionResult> Create(FertVm m)
    {
        if (!await this.CropOkAsync(db, m.CropId)) ModelState.AddModelError(nameof(m.CropId), "Crop");
        if (m.InventoryItemId != null && !await db.InventoryItems.AnyAsync(i => i.Id == m.InventoryItemId) && !ReadyLists.IsReadyProduct(m.InventoryItemId.Value, InventoryCategory.Fertilizer)) ModelState.AddModelError(nameof(m.InventoryItemId), "Product");
        if (!ModelState.IsValid) { await Lists(); return View(m); }
        m.CropId = await ReadyLists.UseCropAsync(db, m.CropId);
        var rec = new FertilizerRecord { CropId = m.CropId, Date = m.Date, Kind = m.Kind, AreaAcres = m.AreaAcres, LabourCost = m.LabourCost, Notes = m.Notes };
        var unstocked = m.InventoryItemId is { } chosen ? await ReadyLists.UnstockedAsync(db, chosen, InventoryCategory.Fertilizer) : null;
        if (unstocked != null) rec.Items.Add(new FertilizerItem { FertilizerRecordId = rec.Id, InventoryItemId = unstocked.Id, Quantity = m.Quantity });
        var lines = unstocked == null && m.InventoryItemId is { } id && m.Quantity > 0 ? new[] { new FertilizerLine { InventoryItemId = id, Quantity = m.Quantity } } : Array.Empty<FertilizerLine>();
        try { await svc.RecordAsync(rec, lines); } catch (InsufficientStockException) { ModelState.AddModelError(nameof(m.Quantity), "Spray.StockShort"); await Lists(); return View(m); }
        TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }
}

// ---------- Irrigation ----------
public class IrrVm { [Required] public Guid PlotId { get; set; } public DateTime Date { get; set; } = DateTime.Today; public IrrigationMethod Method { get; set; } public WaterSourceKind Source { get; set; } [Range(0, 1000)] public decimal DurationHours { get; set; } [Range(0, 1e6)] public decimal ElectricityUnits { get; set; } [Range(0, 1e6)] public decimal DieselLiters { get; set; } [Range(0, 1e9)] public decimal Cost { get; set; } public string? Notes { get; set; } }

[Authorize]
public class IrrigationController(AppDbContext db, FinanceService fin) : Controller
{
    [HasPermission(Modules.Irrigation, "View")]
    public async Task<IActionResult> Index() => View(await db.IrrigationRecords.AsNoTracking().OrderByDescending(i => i.Date).Take(200).ToListAsync());
    async Task Lists() => ViewBag.Plots = await db.Plots.AsNoTracking().Include(p => p.Farm).ToListAsync();
    [HasPermission(Modules.Irrigation, "Add")] public async Task<IActionResult> Create() { await Lists(); return View(new IrrVm()); }
    [HttpPost, HasPermission(Modules.Irrigation, "Add")]
    public async Task<IActionResult> Create(IrrVm m)
    {
        if (m.PlotId != Guid.Empty && !await db.Plots.AnyAsync(p => p.Id == m.PlotId)) ModelState.AddModelError(nameof(m.PlotId), "Plot");
        if (!ModelState.IsValid) { await Lists(); return View(m); }
        m.PlotId = await ReadyLists.UsePlotAsync(db, m.PlotId);
        var r = new IrrigationRecord { PlotId = m.PlotId, Date = m.Date, Method = m.Method, Source = m.Source, DurationHours = m.DurationHours, ElectricityUnits = m.ElectricityUnits, DieselLiters = m.DieselLiters, Cost = m.Cost, Notes = m.Notes };
        db.IrrigationRecords.Add(r);
        if (m.Cost > 0) { var tx = await fin.PostExpenseAsync(TransactionSource.Irrigation, r.Id, m.DieselLiters > 0 ? ExpenseCategory.Diesel : ExpenseCategory.Electricity, m.Cost, m.Date, null, m.PlotId, "Irrigation"); r.FinanceTransactionId = tx.Id; }
        await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }
}

// ---------- Labour ----------
public class WorkerVm { [Required] public string Name { get; set; } = ""; public string? Phone { get; set; } public WageType WageType { get; set; } [Range(0.01, 1e7)] public decimal Rate { get; set; } [Range(0, 1e7)] public decimal OvertimeRate { get; set; } public bool IsPermanent { get; set; } }
public class AttVm { [Required] public Guid WorkerId { get; set; } public DateTime Date { get; set; } = DateTime.Today; [Range(0.01, 1000)] public decimal UnitsWorked { get; set; } = 1; [Range(0, 24)] public decimal OvertimeHours { get; set; } [Range(0, 1e9)] public decimal PaidAmount { get; set; } }
public record WorkerRow(Worker W, decimal Earned, decimal Paid);

[Authorize]
public class LabourController(AppDbContext db, LabourService svc) : Controller
{
    [HasPermission(Modules.Labour, "View")]
    public async Task<IActionResult> Index()
    {
        var ws = await db.Workers.AsNoTracking().OrderBy(w => w.Name).ToListAsync();
        var att = await db.Attendances.AsNoTracking().GroupBy(a => a.WorkerId).Select(g => new { g.Key, E = g.Sum(a => a.WageAmount), P = g.Sum(a => a.PaidAmount) }).ToListAsync();
        return View(ws.Select(w => new WorkerRow(w, att.FirstOrDefault(a => a.Key == w.Id)?.E ?? 0, att.FirstOrDefault(a => a.Key == w.Id)?.P ?? 0)).ToList());
    }
    [HasPermission(Modules.Labour, "Add")] public IActionResult AddWorker() => View(new WorkerVm());
    [HttpPost, HasPermission(Modules.Labour, "Add")]
    public async Task<IActionResult> AddWorker(WorkerVm m)
    {
        if (!ModelState.IsValid) return View(m);
        db.Workers.Add(new Worker { Name = m.Name, Phone = m.Phone, WageType = m.WageType, Rate = m.Rate, OvertimeRate = m.OvertimeRate, IsPermanent = m.IsPermanent });
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }
    async Task Lists() => ViewBag.Workers = await db.Workers.AsNoTracking().OrderBy(w => w.Name).ToListAsync();
    [HasPermission(Modules.Labour, "Add")] public async Task<IActionResult> Attendance(Guid? id) { await Lists(); return View(new AttVm { WorkerId = id ?? Guid.Empty }); }
    [HttpPost, HasPermission(Modules.Labour, "Add")]
    public async Task<IActionResult> Attendance(AttVm m)
    {
        if (ModelState.IsValid && !await db.Workers.AnyAsync(w => w.Id == m.WorkerId)) ModelState.AddModelError(nameof(m.WorkerId), "Val.Required");
        if (ModelState.IsValid)
            try { await svc.RecordAttendanceAsync(m.WorkerId, m.Date, m.UnitsWorked, m.OvertimeHours, m.PaidAmount, null); }
            catch (InvalidOperationException e) { ModelState.AddModelError("", e.Message); }
        if (!ModelState.IsValid) { await Lists(); return View(m); }
        TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }
    [HttpPost, HasPermission(Modules.Labour, "Edit")]
    public async Task<IActionResult> Pay(Guid id, decimal amount)
    {
        if (!await db.Workers.AnyAsync(w => w.Id == id) || amount <= 0) return BadRequest();
        await svc.PayPendingAsync(id, amount); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }
}

// ---------- Loans & insurance ----------
public class LoanVm { public LoanKind Kind { get; set; } [Required] public string Lender { get; set; } = ""; [Range(1, 1e10)] public decimal Principal { get; set; } [Range(0, 100)] public decimal AnnualInterestPercent { get; set; } [Range(1, 600)] public int TenureMonths { get; set; } = 12; public DateTime StartDate { get; set; } = DateTime.Today; }
public class PolicyVm { [Required] public string PolicyNumber { get; set; } = ""; [Required] public string Insurer { get; set; } = ""; public Guid? CropId { get; set; } [Range(0, 1e9)] public decimal Premium { get; set; } [Range(0, 1e10)] public decimal SumInsured { get; set; } public DateTime StartDate { get; set; } = DateTime.Today; public DateTime EndDate { get; set; } = DateTime.Today.AddYears(1); }

[Authorize]
public class LoansController(AppDbContext db, LoanService svc) : Controller
{
    [HasPermission(Modules.Loans, "View")]
    public async Task<IActionResult> Index() { ViewBag.Policies = await db.InsurancePolicies.AsNoTracking().OrderBy(p => p.EndDate).ToListAsync(); return View(await db.Loans.AsNoTracking().OrderByDescending(l => l.StartDate).ToListAsync()); }
    [HasPermission(Modules.Loans, "Add")] public IActionResult Create() => View(new LoanVm());
    [HttpPost, HasPermission(Modules.Loans, "Add")]
    public async Task<IActionResult> Create(LoanVm m)
    {
        if (!ModelState.IsValid) return View(m);
        await svc.CreateAsync(new Loan { Kind = m.Kind, Lender = m.Lender, Principal = m.Principal, AnnualInterestPercent = m.AnnualInterestPercent, TenureMonths = m.TenureMonths, StartDate = m.StartDate });
        TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }
    [HasPermission(Modules.Loans, "View")]
    public async Task<IActionResult> Details(Guid id) { var l = await db.Loans.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id); if (l == null) return NotFound(); ViewBag.Schedule = LoanCalculator.Schedule(l.Principal, l.AnnualInterestPercent, l.TenureMonths); return View(l); }
    [HttpPost, HasPermission(Modules.Loans, "Edit")]
    public async Task<IActionResult> PayNext(Guid id)
    {
        if (!await db.Loans.AnyAsync(l => l.Id == id)) return NotFound();
        try { await svc.PayNextAsync(id); } catch (InvalidOperationException) { return BadRequest(); }
        return RedirectToAction(nameof(Details), new { id });
    }
    [HasPermission(Modules.Loans, "Add")] public async Task<IActionResult> AddPolicy() { ViewBag.Crops = await db.Crops.AsNoTracking().Include(c => c.CropMaster).ToListAsync(); return View(new PolicyVm()); }
    [HttpPost, HasPermission(Modules.Loans, "Add")]
    public async Task<IActionResult> AddPolicy(PolicyVm m)
    {
        if (m.EndDate <= m.StartDate) ModelState.AddModelError(nameof(m.EndDate), "End date must be after start date");
        if (m.CropId != null && !await this.CropOkAsync(db, m.CropId.Value)) ModelState.AddModelError(nameof(m.CropId), "Crop");
        if (!ModelState.IsValid) { ViewBag.Crops = await db.Crops.AsNoTracking().Include(c => c.CropMaster).ToListAsync(); return View(m); }
        if (m.CropId is { } insured) m.CropId = await ReadyLists.UseCropAsync(db, insured);
        var p = new InsurancePolicy { PolicyNumber = m.PolicyNumber, Insurer = m.Insurer, CropId = m.CropId, Premium = m.Premium, SumInsured = m.SumInsured, StartDate = m.StartDate, EndDate = m.EndDate };
        db.InsurancePolicies.Add(p);
        if (m.Premium > 0) db.FinanceTransactions.Add(new FinanceTransaction { Date = m.StartDate, Type = TransactionType.Expense, Category = ExpenseCategory.Other, Amount = m.Premium, PaidAmount = m.Premium, CropId = m.CropId, Source = TransactionSource.Insurance, SourceId = p.Id, Description = $"Insurance premium {m.PolicyNumber}" });
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }
}
