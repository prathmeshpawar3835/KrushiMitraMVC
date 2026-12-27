using System.Net;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class SignUpTests : IClassFixture<AppFactory>
{
    readonly AppFactory _f; public SignUpTests(AppFactory f) => _f = f;

    async Task<(HttpClient C, HttpResponseMessage R)> Register(string type, string? business = null)
    {
        var c = New(_f);
        var r = await Post(c, "/Account/Register", new() { ["AccountType"] = type, ["BusinessName"] = business ?? "", ["FullName"] = "New " + type, ["Email"] = $"s{Guid.NewGuid():N}@t.local", ["Phone"] = Kit.Mobile(), ["Password"] = "Passw0rd!x", ["Consent"] = "true" });
        return (c, r);
    }

    [Theory]
    [InlineData("Farmer", "/Farms/Create")]
    [InlineData("Shop", "/Shops/Profile")]
    [InlineData("Trader", "/Marketplace")]
    [InlineData("Expert", "/Experts/Profile")]
    [InlineData("EquipmentProvider", "/Equipment/My")]
    [InlineData("Vet", "/Vets/Profile")]
    public async Task EachAccountTypeSignsUpAndItsLandingPageWorks(string type, string home)
    {
        var (c, r) = await Register(type, "Biz " + type);
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode); Assert.Equal(home, r.Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync(home)).StatusCode);
        var root = await c.GetAsync("/"); Assert.Equal(type == "Farmer" ? HttpStatusCode.OK : HttpStatusCode.Redirect, root.StatusCode);
        var admin = await c.GetAsync("/Admin"); Assert.Equal(HttpStatusCode.Redirect, admin.StatusCode); Assert.Contains("Denied", admin.Headers.Location!.ToString());
        if (type != "Vet") Assert.Contains("name=\"planId\"", await c.GetStringAsync("/Subscription")); // owner sees a buy button (vets have no paid plan)
    }

    [Theory] [InlineData("Admin")] [InlineData("6")] [InlineData("99")]
    public async Task PrivilegedOrUnknownAccountTypesAreRefused(string type)
    {
        var (_, r) = await Register(type); Assert.Equal(HttpStatusCode.OK, r.StatusCode); // form re-shown, nothing created
    }

    [Fact] public async Task NewShopCanListProductsButIsHiddenUntilVerified()
    {
        var (shop, _) = await Register("Shop", "Fresh Agro");
        Assert.Equal(HttpStatusCode.Redirect, (await Post(shop, "/Shops/Profile", new() { ["Name"] = "Fresh Agro", ["LicenseNo"] = "LIC-9" })).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(shop, "/Shops/AddProduct", new() { ["Name"] = "UnverifiedProd", ["PackSize"] = "1", ["PackUnit"] = "L", ["Mrp"] = "100", ["Price"] = "90", ["InStock"] = "true" })).StatusCode);
        Assert.DoesNotContain("UnverifiedProd", await (await Login(_f, "farmer")).GetStringAsync("/Shops")); // no query, so the text cannot be a mere echo of the search box
    }

    [Fact] public async Task FarmerCanReachCheckoutAndGetsHonestMessage_NotAccessDenied()
    {
        var (c, _) = await Register("Farmer"); var html = await c.GetStringAsync("/Subscription");
        var ids = System.Text.RegularExpressions.Regex.Matches(html, "name=\"planId\" value=\"" + G + "\"").Select(m => m.Groups[1].Value).ToList();
        Assert.NotEmpty(ids);
        var r = await Post(c, "/Subscription", "/Subscription/Checkout", new() { ["planId"] = ids[^1] });
        Assert.Equal("/Subscription", r.Headers.Location!.ToString()); Assert.Contains("ऑनलाइन पेमेंट जोडलेले नाही", System.Net.WebUtility.HtmlDecode(await c.GetStringAsync("/Subscription")));
    }

    [Fact] public async Task CannotBuyAnotherAudiencesPlan()
    {
        var (shop, _) = await Register("Shop"); var shopPlan = Id(await shop.GetStringAsync("/Subscription"), "name=\"planId\" value=\"" + G);
        var (farmer, _) = await Register("Farmer");
        await Post(farmer, "/Subscription", "/Subscription/Checkout", new() { ["planId"] = shopPlan });
        Assert.Contains("Plan not found", await farmer.GetStringAsync("/Subscription"));
    }
}
