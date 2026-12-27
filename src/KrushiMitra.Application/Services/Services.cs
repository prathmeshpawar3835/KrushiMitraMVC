using KrushiMitra.Application.Abstractions;
using KrushiMitra.Application.Calculators;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Application.Services;

public class InsufficientStockException(string item, decimal available, decimal requested)
    : Exception($"Insufficient stock for {item}: available {available}, requested {requested}");

public class InventoryService(IAppDbContext db)
{
    public async Task<StockMovement> InwardAsync(Guid itemId, decimal qty, decimal unitCost, string? batch, DateTime? expiry, Guid? supplierId, string? reference)
    {
        var item = await db.InventoryItems.FirstAsync(i => i.Id == itemId);
        var newQty = item.StockQuantity + qty;
        item.AverageCost = newQty <= 0 ? unitCost : Math.Round((item.StockQuantity * item.AverageCost + qty * unitCost) / newQty, 4);
        item.StockQuantity = newQty;
        var mv = new StockMovement { InventoryItemId = itemId, Type = StockMovementType.Inward, Quantity = qty, UnitCost = unitCost, BatchNumber = batch, ExpiryDate = expiry, SupplierId = supplierId, Reference = reference };
        db.StockMovements.Add(mv);
        return mv;
    }

    /// <summary>Deducts stock (not saved until caller saves) and returns the unit cost used.</summary>
    public async Task<decimal> ConsumeAsync(Guid itemId, decimal qty, string reference)
    {
        var item = await db.InventoryItems.FirstAsync(i => i.Id == itemId);
        if (item.StockQuantity < qty) throw new InsufficientStockException(item.Name, item.StockQuantity, qty);
        item.StockQuantity -= qty;
        db.StockMovements.Add(new StockMovement { InventoryItemId = itemId, Type = StockMovementType.Consumption, Quantity = qty, UnitCost = item.AverageCost, Reference = reference });
        return item.AverageCost;
    }
}

public class FinanceService(IAppDbContext db)
{
    /// <summary>Creates the single ledger entry for a source record; returns existing one if already posted (no double counting).</summary>
    public async Task<FinanceTransaction> PostExpenseAsync(TransactionSource source, Guid sourceId, ExpenseCategory category, decimal amount,
        DateTime date, Guid? cropId, Guid? plotId, string? description, decimal paid = -1)
    {
        var existing = await db.FinanceTransactions.FirstOrDefaultAsync(t => t.Source == source && t.SourceId == sourceId);
        if (existing != null)
        {
            existing.Amount = amount; existing.Date = date; existing.Description = description;
            return existing;
        }
        var tx = new FinanceTransaction { Source = source, SourceId = sourceId, Type = TransactionType.Expense, Category = category,
            Amount = amount, PaidAmount = paid < 0 ? amount : paid, Date = date, CropId = cropId, PlotId = plotId, Description = description };
        db.FinanceTransactions.Add(tx);
        return tx;
    }
}

public class SprayLine { public Guid InventoryItemId { get; set; } public decimal Quantity { get; set; } public string? BatchNumber { get; set; } public string? Dosage { get; set; } }

public class SprayService(IAppDbContext db, InventoryService inventory, FinanceService finance)
{
    public async Task<SprayRecord> RecordAsync(SprayRecord spray, IEnumerable<SprayLine> lines, CancellationToken ct = default)
    {
        if (!string.IsNullOrEmpty(spray.ClientRequestId))
        {
            var dup = await db.SprayRecords.FirstOrDefaultAsync(s => s.ClientRequestId == spray.ClientRequestId, ct);
            if (dup != null) return dup; // idempotent: offline retry
        }
        db.SprayRecords.Add(spray);
        decimal product = 0;
        foreach (var l in lines)
        {
            var unit = await inventory.ConsumeAsync(l.InventoryItemId, l.Quantity, $"Spray {spray.Id}");
            product += unit * l.Quantity;
            spray.Items.Add(new SprayItem { SprayRecordId = spray.Id, InventoryItemId = l.InventoryItemId, Quantity = l.Quantity, UnitCost = unit, BatchNumber = l.BatchNumber, Dosage = l.Dosage });
        }
        spray.ProductCost = product;
        spray.TotalCost = SprayCalculator.Total(product, spray.LabourCost, spray.EquipmentCost, spray.TransportCost);
        // Product cost was already expensed at purchase time; spray ledger entry only carries labour/equipment/transport to avoid double counting.
        var operational = spray.TotalCost - product;
        if (operational > 0)
        {
            var tx = await finance.PostExpenseAsync(TransactionSource.Spray, spray.Id, ExpenseCategory.Labour, operational, spray.SprayDate, spray.CropId, null, "Spray operating cost");
            spray.FinanceTransactionId = tx.Id;
        }
        await db.SaveChangesAsync(ct);
        return spray;
    }
}

public class FertilizerLine { public Guid InventoryItemId { get; set; } public decimal Quantity { get; set; } }

public class FertilizerService(IAppDbContext db, InventoryService inventory, FinanceService finance)
{
    public async Task<FertilizerRecord> RecordAsync(FertilizerRecord rec, IEnumerable<FertilizerLine> lines, CancellationToken ct = default)
    {
        db.FertilizerRecords.Add(rec);
        decimal product = 0;
        foreach (var l in lines)
        {
            var unit = await inventory.ConsumeAsync(l.InventoryItemId, l.Quantity, $"Fertilizer {rec.Id}");
            product += unit * l.Quantity;
            rec.Items.Add(new FertilizerItem { FertilizerRecordId = rec.Id, InventoryItemId = l.InventoryItemId, Quantity = l.Quantity, UnitCost = unit });
        }
        rec.ProductCost = product;
        rec.TotalCost = product + rec.LabourCost;
        if (rec.LabourCost > 0)
            rec.FinanceTransactionId = (await finance.PostExpenseAsync(TransactionSource.Fertilizer, rec.Id, ExpenseCategory.Labour, rec.LabourCost, rec.Date, rec.CropId, null, "Fertilizer application labour")).Id;
        await db.SaveChangesAsync(ct);
        return rec;
    }
}

public class LabourService(IAppDbContext db, FinanceService finance)
{
    /// <summary>Records attendance, computes the wage and posts ONE ledger entry (paid vs pending tracked via Outstanding).</summary>
    public async Task<Attendance> RecordAttendanceAsync(Guid workerId, DateTime date, decimal units, decimal overtimeHours, decimal paid, Guid? plotId)
    {
        var w = await db.Workers.FirstAsync(x => x.Id == workerId);
        if (await db.Attendances.AnyAsync(a => a.WorkerId == workerId && a.Date == date.Date))
            throw new InvalidOperationException("Attendance already recorded for this worker and date.");
        var wage = Calculators.WageCalculator.Wage(units, w.Rate, overtimeHours, w.OvertimeRate);
        if (paid > wage) throw new InvalidOperationException("Paid amount exceeds wage.");
        var a = new Attendance { WorkerId = workerId, Date = date.Date, UnitsWorked = units, OvertimeHours = overtimeHours, WageAmount = wage, PaidAmount = paid, PlotId = plotId };
        db.Attendances.Add(a);
        if (wage > 0) await finance.PostExpenseAsync(TransactionSource.Labour, a.Id, ExpenseCategory.Labour, wage, date, null, plotId, $"Wage: {w.Name}", paid);
        await db.SaveChangesAsync();
        return a;
    }

    /// <summary>Pays pending wages oldest first; updates attendance and the matching ledger rows.</summary>
    public async Task<decimal> PayPendingAsync(Guid workerId, decimal amount)
    {
        var rows = await db.Attendances.Where(a => a.WorkerId == workerId && a.PaidAmount < a.WageAmount).OrderBy(a => a.Date).ToListAsync();
        var left = amount;
        foreach (var a in rows)
        {
            if (left <= 0) break;
            var pay = Math.Min(left, a.WageAmount - a.PaidAmount);
            a.PaidAmount += pay; left -= pay;
            var tx = await db.FinanceTransactions.FirstOrDefaultAsync(t => t.Source == TransactionSource.Labour && t.SourceId == a.Id);
            if (tx != null) tx.PaidAmount = a.PaidAmount;
        }
        await db.SaveChangesAsync();
        return amount - left;
    }
}

public class LoanService(IAppDbContext db, FinanceService finance)
{
    public async Task<Loan> CreateAsync(Loan loan)
    {
        loan.Emi = Calculators.LoanCalculator.Emi(loan.Principal, loan.AnnualInterestPercent, loan.TenureMonths);
        db.Loans.Add(loan); await db.SaveChangesAsync(); return loan;
    }

    /// <summary>Pays the next installment: reduces principal, expenses only the interest part (principal repayment is not a farm expense).</summary>
    public async Task<Calculators.LoanCalculator.Installment> PayNextAsync(Guid loanId)
    {
        var loan = await db.Loans.FirstAsync(l => l.Id == loanId);
        var sched = Calculators.LoanCalculator.Schedule(loan.Principal, loan.AnnualInterestPercent, loan.TenureMonths);
        if (loan.InstallmentsPaid >= sched.Count) throw new InvalidOperationException("Loan already fully repaid.");
        var inst = sched[loan.InstallmentsPaid];
        loan.InstallmentsPaid++; loan.PrincipalPaid += inst.PrincipalPart;
        if (inst.Interest > 0)
            await finance.PostExpenseAsync(TransactionSource.Loan, Guid.NewGuid(), ExpenseCategory.LoanInterest, inst.Interest, DateTime.Today, null, null, $"Interest {loan.Lender} #{inst.No}");
        await db.SaveChangesAsync();
        return inst;
    }
}
