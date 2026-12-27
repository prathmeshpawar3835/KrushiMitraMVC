using System.Net;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class VetStockTests
{
    static async Task<T> Db<T>(AppFactory f, Func<AppDbContext, Task<T>> q) { using var s = f.Services.CreateScope(); return await q(s.ServiceProvider.GetRequiredService<AppDbContext>()); }
    static async Task<string> Page(HttpClient c, string url) => WebUtility.HtmlDecode(await c.GetStringAsync(url));
    static string Today => DateTime.Today.ToString("yyyy-MM-dd");

    [Fact] public async Task StockIsPagedCorrectedLoggedAndCanHaveAPicture()
    {
        using var f = new AppFactory(); var vet = await Login(f, "vet");
        var page = await Page(vet, "/VetWork/Medicines");
        Assert.Contains("page=2", page);
        Assert.Equal(25, System.Text.RegularExpressions.Regex.Matches(page, "href=\"/VetWork/Medicine/").Count);
        var med = await Db(f, d => d.VetMedicines.IgnoreQueryFilters().OrderBy(x => x.Name).FirstAsync());

        var jpg = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 7 };
        var form = new MultipartFormDataContent { { new StringContent("12"), "stock" }, { new StringContent("40"), "sellRate" }, { new StringContent("2"), "minStock" }, { new StringContent("मोजणी"), "note" },
            { new ByteArrayContent(jpg), "photo", "m.jpg" }, { new StringContent(await Token(vet, $"/VetWork/Medicine/{med.Id}")), "__RequestVerificationToken" } };
        Assert.Equal(HttpStatusCode.Redirect, (await vet.PostAsync($"/VetWork/Medicine/{med.Id}", form)).StatusCode);
        var log = await Db(f, d => d.VetStockLogs.IgnoreQueryFilters().SingleAsync());
        Assert.Equal((12m, 12m, "Manual", "मोजणी"), (log.Change, log.StockAfter, log.Reason, log.Note));
        Assert.Equal(HttpStatusCode.OK, (await vet.GetAsync($"/Visits/Photo/{med.Id}")).StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, (await (await Login(f, "farmer")).GetAsync($"/Visits/Photo/{med.Id}")).StatusCode);

        await Post(vet, "/VetWork/Create", new() { ["Date"] = Today, ["FarmerName"] = "Ganpat", ["FarmerPhone"] = "9000000001", ["Animal"] = "Cow", ["Disease"] = "ताप", ["VisitFee"] = "100", ["Paid"] = "0", ["ToKhata"] = "true",
            ["Lines[0].MedicineId"] = med.Id.ToString(), ["Lines[0].Quantity"] = "2", ["Lines[0].Rate"] = "40" });
        Assert.Contains("−2", (await Page(vet, $"/VetWork/Medicine/{med.Id}")).Replace("-2", "−2"));
        var quick = await Page(vet, "/VetWork/Quick"); // the customer can be searched, with what is still owed
        Assert.Contains("data-name=\"Ganpat\"", quick); Assert.Contains("data-due=\"180\"", quick);
    }

    [Fact] public async Task BlankBoxesDoNotStopABillAndRealMistakesAreNamed()
    {
        using var f = new AppFactory(); var vet = await Login(f, "vet");
        // the full form always sends every medicine row, filled or not
        var d = new Dictionary<string, string> { ["Date"] = Today, ["FarmerName"] = "Ganpat", ["FarmerPhone"] = "", ["Animal"] = "Cow", ["Disease"] = "ताप", ["VisitFee"] = "", ["Paid"] = "" };
        for (var i = 0; i < 10; i++) { d[$"Lines[{i}].MedicineId"] = ""; d[$"Lines[{i}].Quantity"] = ""; d[$"Lines[{i}].Rate"] = ""; }
        Assert.Equal(HttpStatusCode.Redirect, (await Post(vet, "/VetWork/Create", d)).StatusCode);

        var bad = await Post(vet, "/VetWork/Create", new() { ["Date"] = Today, ["FarmerName"] = "Ganpat", ["FarmerPhone"] = "123", ["Animal"] = "Cow", ["Disease"] = "ताप" });
        Assert.Contains("class=\"alert err pop\">मोबाईल नंबर:", WebUtility.HtmlDecode(await bad.Content.ReadAsStringAsync()));
    }

    [Fact] public async Task HelpAndPlanScreensSpeakToTheDoctor()
    {
        using var f = new AppFactory(); var vet = await Login(f, "vet"); var farmer = await Login(f, "farmer");
        Assert.Contains("झटपट बिल कसं करायचं?", await Page(vet, "/Help"));
        Assert.DoesNotContain("झटपट बिल कसं करायचं?", await Page(farmer, "/Help"));
        var plan = await Page(vet, "/Subscription");
        Assert.Contains("पशुवैद्य डॉक्टरांसाठी प्लॅन", plan); Assert.Contains("औषध साठा, खरेदी आणि मुदत", plan);
    }
}
