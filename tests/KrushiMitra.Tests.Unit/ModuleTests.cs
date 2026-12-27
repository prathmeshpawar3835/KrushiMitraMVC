using KrushiMitra.Application.Services;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Tests.Unit;

public class ModuleTests
{
    [Fact] public async Task FertilizerDeductsStockAndLedgerHasOnlyLabour()
    {
        using var d = new Db(); var db = d.For(Guid.NewGuid()); var inv = new InventoryService(db);
        var farm = new Farm { Name = "F" }; var crop = new Crop { Plot = new Plot { Name = "P", Farm = farm }, CropMaster = new CropMaster { NameEn = "Onion" } }; db.Crops.Add(crop);
        var item = new InventoryItem { Name = "Urea", Category = InventoryCategory.Fertilizer, Unit = "kg" }; db.InventoryItems.Add(item); await db.SaveChangesAsync();
        await inv.InwardAsync(item.Id, 100, 6, null, null, null, "po"); await db.SaveChangesAsync();
        var svc = new FertilizerService(db, inv, new FinanceService(db));
        var r = await svc.RecordAsync(new FertilizerRecord { CropId = crop.Id, LabourCost = 200, AreaAcres = 1 }, new[] { new FertilizerLine { InventoryItemId = item.Id, Quantity = 50 } });
        Assert.Equal(50, (await db.InventoryItems.FindAsync(item.Id))!.StockQuantity);
        Assert.Equal(300, r.ProductCost); Assert.Equal(500, r.TotalCost);
        Assert.Equal(200, (await db.FinanceTransactions.SingleAsync()).Amount);
    }

    [Fact] public async Task InwardUsesWeightedAverageCost()
    {
        using var d = new Db(); var db = d.For(Guid.NewGuid()); var inv = new InventoryService(db);
        var item = new InventoryItem { Name = "X" }; db.InventoryItems.Add(item); await db.SaveChangesAsync();
        await inv.InwardAsync(item.Id, 10, 100, null, null, null, null); await inv.InwardAsync(item.Id, 10, 200, null, null, null, null); await db.SaveChangesAsync();
        Assert.Equal(150, (await db.InventoryItems.FindAsync(item.Id))!.AverageCost);
    }

    static async Task<(LabourService svc, Worker w, Db.Holder h)> Labour(Db d)
    {
        var db = d.For(Guid.NewGuid()); var w = new Worker { Name = "Sunil", Rate = 500, OvertimeRate = 80 }; db.Workers.Add(w); await db.SaveChangesAsync();
        return (new LabourService(db, new FinanceService(db)), w, new Db.Holder(db));
    }

    [Fact] public async Task AttendanceComputesWageWithOvertimeAndPostsLedger()
    {
        using var d = new Db(); var (svc, w, h) = await Labour(d);
        var a = await svc.RecordAttendanceAsync(w.Id, DateTime.Today, 1, 2, 300, null);
        Assert.Equal(660, a.WageAmount); // 500 + 2*80
        var tx = await h.Db.FinanceTransactions.SingleAsync(); Assert.Equal(660, tx.Amount); Assert.Equal(360, tx.Outstanding);
    }

    [Fact] public async Task DuplicateAttendanceAndOverpaymentRejected()
    {
        using var d = new Db(); var (svc, w, _) = await Labour(d);
        await svc.RecordAttendanceAsync(w.Id, DateTime.Today, 1, 0, 0, null);
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.RecordAttendanceAsync(w.Id, DateTime.Today, 1, 0, 0, null));
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.RecordAttendanceAsync(w.Id, DateTime.Today.AddDays(-1), 1, 0, 9999, null));
    }

    [Fact] public async Task PayPendingClearsOldestFirstAndSyncsLedger()
    {
        using var d = new Db(); var (svc, w, h) = await Labour(d);
        await svc.RecordAttendanceAsync(w.Id, DateTime.Today.AddDays(-2), 1, 0, 0, null);
        await svc.RecordAttendanceAsync(w.Id, DateTime.Today.AddDays(-1), 1, 0, 0, null);
        var applied = await svc.PayPendingAsync(w.Id, 700);
        Assert.Equal(700, applied);
        var att = await h.Db.Attendances.OrderBy(a => a.Date).ToListAsync();
        Assert.Equal(500, att[0].PaidAmount); Assert.Equal(200, att[1].PaidAmount);
        Assert.Equal(300, (await h.Db.FinanceTransactions.ToListAsync()).Sum(t => t.Outstanding));
    }

    [Fact] public async Task LoanPayNextReducesPrincipalAndExpensesOnlyInterest()
    {
        using var d = new Db(); var db = d.For(Guid.NewGuid()); var svc = new LoanService(db, new FinanceService(db));
        var loan = await svc.CreateAsync(new Loan { Lender = "SBI", Principal = 120000, AnnualInterestPercent = 12, TenureMonths = 12 });
        Assert.InRange(loan.Emi, 10661m, 10662m);
        var inst = await svc.PayNextAsync(loan.Id);
        Assert.Equal(1200, inst.Interest);
        Assert.Equal(1200, (await db.FinanceTransactions.SingleAsync()).Amount);
        Assert.Equal(inst.PrincipalPart, (await db.Loans.FindAsync(loan.Id))!.PrincipalPaid);
        for (var i = 1; i < 12; i++) await svc.PayNextAsync(loan.Id);
        Assert.Equal(120000, (await db.Loans.FindAsync(loan.Id))!.PrincipalPaid);
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.PayNextAsync(loan.Id));
    }
}
