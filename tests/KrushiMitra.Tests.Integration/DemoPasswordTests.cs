using System.Net;
using Microsoft.AspNetCore.Hosting;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class DemoPasswordTests
{
    [Fact] public async Task ShortDemoPasswordWorksForDemoAccountsButNotForSignUp()
    {
        using var f = new AppFactory(); using var g = f.WithWebHostBuilder(b => b.UseSetting("Seed:DemoPassword", "1234"));
        HttpClient Client() => g.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        foreach (var email in new[] { "farmer@demo.krushimitra.local", "admin@krushimitra.local" })
            Assert.Equal(HttpStatusCode.Redirect, (await Post(Client(), "/Account/Login", new() { ["Email"] = email, ["Password"] = "1234" })).StatusCode);
        var r = await Post(Client(), "/Account/Register", new() { ["AccountType"] = "Farmer", ["FullName"] = "Weak", ["Email"] = "weak@t.local", ["Phone"] = Kit.Mobile(), ["Password"] = "1234", ["Consent"] = "true" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode); // refused
    }
}
