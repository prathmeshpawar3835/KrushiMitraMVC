using System.Net;
using Microsoft.AspNetCore.Hosting;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class FarmerOnlyTests
{
    static async Task<HttpClient> SignIn(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> g, string email)
    {
        var c = g.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await Post(c, "/Account/Login", new() { ["Email"] = email, ["Password"] = "Demo@12345" }); return c;
    }

    [Fact] public async Task FarmerOnlyModeHidesProviderScreensAndAdminSeesNoFarmScreens()
    {
        using var f = new AppFactory(); using var g = f.WithWebHostBuilder(b => b.UseSetting("App:FarmerOnly", "true"));
        var farmer = await SignIn(g, "farmer@demo.krushimitra.local");
        foreach (var url in new[] { "/Marketplace", "/Shops", "/Equipment", "/Experts" }) Assert.Contains("Denied", (await farmer.GetAsync(url)).Headers.Location?.ToString() ?? "");
        foreach (var url in new[] { "/", "/Khata", "/Finance", "/Farms", "/Community" }) Assert.Equal(HttpStatusCode.OK, (await farmer.GetAsync(url)).StatusCode);
        var reg = await g.CreateClient().GetStringAsync("/Account/Register"); Assert.Contains("value=\"Vet\"", reg); Assert.DoesNotContain("value=\"Shop\"", reg);

        var admin = await SignIn(g, "admin@krushimitra.local");
        Assert.Equal("/Admin", (await admin.GetAsync("/")).Headers.Location!.ToString());
        foreach (var url in new[] { "/Farms", "/Finance", "/Khata", "/Diary", "/Documents", "/Inventory" }) Assert.Contains("Denied", (await admin.GetAsync(url)).Headers.Location?.ToString() ?? "");
        var menu = await admin.GetStringAsync("/Admin"); Assert.DoesNotContain("href=\"/Finance\"", menu); Assert.Contains("href=\"/Admin/Users\"", menu);
    }
}
