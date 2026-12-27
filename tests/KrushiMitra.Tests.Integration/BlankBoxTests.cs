using System.Net;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class BlankBoxTests
{
    static async Task<T> Db<T>(AppFactory f, Func<AppDbContext, Task<T>> q) { using var s = f.Services.CreateScope(); return await q(s.ServiceProvider.GetRequiredService<AppDbContext>()); }

    [Fact] public async Task AFarmerMayLeaveOptionalNumbersEmpty()
    {
        using var f = new AppFactory(); var c = await Login(f, "farmer");
        var today = DateTime.Today.ToString("yyyy-MM-dd");
        Assert.Equal(HttpStatusCode.Redirect, (await Post(c, "/Diary/Create", new() { ["Type"] = "Other", ["Date"] = today, ["Cost"] = "", ["Quantity"] = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(c, "/Farms/Create", new() { ["Name"] = "नवीन शेत", ["AreaAcres"] = "2", ["Ownership"] = "Owned", ["AnnualBudget"] = "" })).StatusCode);

        // a number that really is needed still has to be more than zero
        var page = WebUtility.HtmlDecode(await (await Post(c, "/Finance/Create", new() { ["Type"] = "Expense", ["Date"] = today, ["Category"] = "Other", ["Amount"] = "", ["Mode"] = "Cash" })).Content.ReadAsStringAsync());
        Assert.Contains("रक्कम: 0.01", page);
        Assert.False(await Db(f, d => d.FinanceTransactions.IgnoreQueryFilters().AnyAsync(t => t.Amount == 0)));
    }

    [Fact] public async Task SimpleListFormsNameTheWrongBoxInMarathi()
    {
        using var f = new AppFactory(); var c = await Login(f, "farmer");
        var page = WebUtility.HtmlDecode(await (await Post(c, "/m/animals/create", new() { ["TagNo"] = "", ["Species"] = "Cow" })).Content.ReadAsStringAsync());
        Assert.Contains("class=\"alert err pop\">कान क्रमांक:", page);
        Assert.Contains("data-add=\"/m/animals/create\"", await c.GetStringAsync("/m/milk/create"));
    }
}
