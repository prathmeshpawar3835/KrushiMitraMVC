using KrushiMitra.Application.Abstractions;
using KrushiMitra.Application.Calculators;
using KrushiMitra.Application.Services;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Tests.Unit;

public class FakeUser(Guid tenant, bool admin = false) : ICurrentUser
{
    public Guid? UserId => Guid.NewGuid();
    public Guid TenantId => tenant;
    public bool IsAuthenticated => true;
    public bool IsSuperAdmin => admin;
    public bool HasPermission(string module, string action) => true;
}

public sealed class Db : IDisposable
{
    readonly SqliteConnection _c = new("DataSource=:memory:");
    public Db() { _c.Open(); }
    public AppDbContext For(Guid tenant, bool admin = false)
    {
        var o = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_c).Options;
        var ctx = new AppDbContext(o, new FakeUser(tenant, admin));
        ctx.Database.EnsureCreated();
        return ctx;
    }
    public void Dispose() => _c.Dispose();
    public record Holder(KrushiMitra.Persistence.AppDbContext Db);
}

public class CalculatorTests
{
    [Fact] public void SprayTotalAndPerAcre() { var t = SprayCalculator.Total(1000, 300, 150, 50); Assert.Equal(1500, t); Assert.Equal(750, SprayCalculator.PerAcre(t, 2)); }
    [Fact] public void PerAcreZeroAreaIsZero() => Assert.Equal(0, SprayCalculator.PerAcre(100, 0));
    [Fact] public void WageDailyWithOvertime() => Assert.Equal(1100, WageCalculator.Wage(2, 500, 2, 50));
    [Fact] public void HarvestNetAndYield() { Assert.Equal(900, HarvestCalculator.NetKg(1000, 60, 40)); Assert.Equal(450, HarvestCalculator.YieldPerAcre(900, 2)); }
    [Fact] public void EmiMatchesKnownValue() => Assert.InRange(LoanCalculator.Emi(100000, 12, 12), 8884m, 8885m);
    [Fact] public void ScheduleEndsAtZero() { var s = LoanCalculator.Schedule(100000, 12, 12); Assert.Equal(12, s.Count); Assert.Equal(0, s[^1].Balance); }
    [Fact] public void ProfitMetrics()
    {
        var r = ProfitCalculator.Calculate(revenue: 300000, expenses: 200000, netKg: 5000, acres: 2);
        Assert.Equal(100000, r.Profit); Assert.Equal(40, r.CostPerKg); Assert.Equal(4000, r.CostPerQuintal);
        Assert.Equal(50000, r.ProfitPerAcre); Assert.Equal(50, r.RoiPercent);
    }
    [Fact] public void UnitConversions() { Assert.Equal(0.5m, UnitConverter.GunthaToAcre(20)); Assert.Equal(1000, UnitConverter.QuintalToKg(10)); }
}

public class ServiceTests
{
    static (SprayService s, InventoryService inv, AppDbContext db) Make(Db d, Guid tenant)
    {
        var db = d.For(tenant); var inv = new InventoryService(db);
        return (new SprayService(db, inv, new FinanceService(db)), inv, db);
    }

    static async Task<Guid> NewCrop(AppDbContext db)
    {
        var farm = new Farm { Name = "F" }; var plot = new Plot { Name = "P", Farm = farm }; var cm = new CropMaster { NameEn = "Pomegranate" };
        var crop = new Crop { Plot = plot, CropMaster = cm }; db.Crops.Add(crop); await db.SaveChangesAsync(); return crop.Id;
    }

    [Fact] public async Task SprayDeductsStockAndPostsSingleLedgerEntry()
    {
        using var d = new Db(); var tenant = Guid.NewGuid(); var (svc, inv, db) = Make(d, tenant);
        var crop = await NewCrop(db);
        var item = new InventoryItem { Name = "Imidacloprid", Unit = "ml", StockQuantity = 0 }; db.InventoryItems.Add(item); await db.SaveChangesAsync();
        await inv.InwardAsync(item.Id, 1000, 2, "B1", null, null, "PO1"); await db.SaveChangesAsync();
        var spray = new SprayRecord { CropId = crop, AreaAcres = 2, LabourCost = 300, EquipmentCost = 100, TransportCost = 0 };
        var r = await svc.RecordAsync(spray, new[] { new SprayLine { InventoryItemId = item.Id, Quantity = 200 } });
        Assert.Equal(800, (await db.InventoryItems.FindAsync(item.Id))!.StockQuantity);
        Assert.Equal(400 + 400, r.TotalCost);
        Assert.Equal(1, await db.FinanceTransactions.CountAsync(t => t.SourceId == r.Id));
        Assert.Equal(400, (await db.FinanceTransactions.SingleAsync()).Amount); // product cost not double counted
    }

    [Fact] public async Task SprayInsufficientStockThrows()
    {
        using var d = new Db(); var (svc, _, db) = Make(d, Guid.NewGuid());
        var item = new InventoryItem { Name = "X", StockQuantity = 5 }; db.InventoryItems.Add(item); await db.SaveChangesAsync();
        await Assert.ThrowsAsync<InsufficientStockException>(() => svc.RecordAsync(new SprayRecord { CropId = Guid.NewGuid() }, new[] { new SprayLine { InventoryItemId = item.Id, Quantity = 10 } }));
    }

    [Fact] public async Task DuplicateOfflineSyncIsIdempotent()
    {
        using var d = new Db(); var (svc, _, db) = Make(d, Guid.NewGuid());
        var crop = await NewCrop(db);
        await svc.RecordAsync(new SprayRecord { CropId = crop, LabourCost = 100, ClientRequestId = "abc" }, Array.Empty<SprayLine>());
        await svc.RecordAsync(new SprayRecord { CropId = crop, LabourCost = 100, ClientRequestId = "abc" }, Array.Empty<SprayLine>());
        Assert.Equal(1, await db.SprayRecords.CountAsync());
        Assert.Equal(1, await db.FinanceTransactions.CountAsync());
    }

    [Fact] public async Task TenantIsolationHidesOtherTenantsData()
    {
        using var d = new Db(); var a = Guid.NewGuid(); var b = Guid.NewGuid();
        var dbA = d.For(a); dbA.Farms.Add(new Farm { Name = "A-farm", AreaAcres = 5 }); await dbA.SaveChangesAsync();
        var dbB = d.For(b); dbB.Farms.Add(new Farm { Name = "B-farm", AreaAcres = 3 }); await dbB.SaveChangesAsync();
        Assert.Equal("A-farm", (await d.For(a).Farms.SingleAsync()).Name);
        Assert.Equal("B-farm", (await d.For(b).Farms.SingleAsync()).Name);
        Assert.Equal(2, await d.For(Guid.NewGuid(), admin: true).Farms.CountAsync());
        Assert.Empty(await d.For(Guid.NewGuid()).Farms.ToListAsync());
    }

    [Fact] public async Task SoftDeleteHidesRecord()
    {
        using var d = new Db(); var t = Guid.NewGuid(); var db = d.For(t);
        var f = new Farm { Name = "gone" }; db.Farms.Add(f); await db.SaveChangesAsync();
        db.Farms.Remove(f); await db.SaveChangesAsync();
        Assert.Empty(await db.Farms.ToListAsync());
        Assert.Single(await db.Farms.IgnoreQueryFilters().ToListAsync());
    }
}
