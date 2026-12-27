using System.Net;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class QuickBillTests
{
    static async Task<T> Db<T>(AppFactory f, Func<AppDbContext, Task<T>> q) { using var s = f.Services.CreateScope(); return await q(s.ServiceProvider.GetRequiredService<AppDbContext>()); }

    [Fact] public async Task DoctorBillsFromOneScreenByTappingMedicines()
    {
        using var f = new AppFactory(); var vet = await Login(f, "vet");
        await vet.GetStringAsync("/VetWork/Quick"); // fills the catalogue
        var meds = await Db(f, d => d.VetMedicines.IgnoreQueryFilters().OrderBy(x => x.Name).Take(2).Select(x => x.Id).ToListAsync());
        var used = meds[0].ToString(); var unused = meds[1].ToString();
        // exactly as the browser sends it: untouched medicines go along with quantity 0
        var r = await Post(vet, "/VetWork/Quick", new() { ["FarmerName"] = "Ganpat", ["Animal"] = "Cow", ["Disease"] = "ताप", ["Date"] = DateTime.Today.ToString("yyyy-MM-dd"), ["Village"] = "", ["FarmerPhone"] = "", ["ToKhata"] = "true",
            ["Lines[0].MedicineId"] = used, ["Lines[0].Quantity"] = "2", ["Lines[0].Rate"] = "50", ["Lines[1].MedicineId"] = unused, ["Lines[1].Quantity"] = "0", ["Lines[1].Rate"] = "10", ["VisitFee"] = "300", ["Paid"] = "100" });
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        var bill = await Db(f, d => d.VetCases.IgnoreQueryFilters().SingleAsync());
        Assert.Equal((400m, 100m), (bill.Total, bill.Paid));
        Assert.Equal(1, await Db(f, d => d.VetCaseMedicines.IgnoreQueryFilters().CountAsync()));

        var mistake = await Post(vet, "/VetWork/Quick", new() { ["FarmerName"] = "Ganpat", ["Animal"] = "Cow", ["Disease"] = "ताप", ["VisitFee"] = "100", ["Paid"] = "900" });
        Assert.Contains("id=\"caseForm\"", await mistake.Content.ReadAsStringAsync()); // the same screen comes back
    }

    [Fact] public async Task FarmerSavesAndStaysOnTheQuickScreen()
    {
        using var f = new AppFactory(); var farmer = await Login(f, "farmer");
        Assert.Contains("href=\"/Finance/Quick\"", await farmer.GetStringAsync("/"));
        var before = await Db(f, d => d.FinanceTransactions.IgnoreQueryFilters().CountAsync());
        var r = await Post(farmer, "/Finance/Quick", new() { ["Date"] = DateTime.Today.ToString("yyyy-MM-dd"), ["Type"] = "Expense", ["Category"] = "5", ["Mode"] = "Cash", ["Amount"] = "750", ["PaidAmount"] = "0" });
        Assert.Equal("/Finance/Quick", r.Headers.Location?.ToString());
        var row = await Db(f, d => d.FinanceTransactions.IgnoreQueryFilters().OrderByDescending(t => t.CreatedAtUtc).FirstAsync());
        Assert.Equal(before + 1, await Db(f, d => d.FinanceTransactions.IgnoreQueryFilters().CountAsync()));
        Assert.Equal((750m, 0m), (row.Amount, row.PaidAmount));
    }
}
