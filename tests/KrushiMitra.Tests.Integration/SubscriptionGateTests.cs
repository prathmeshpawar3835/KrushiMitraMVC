using System.Net;
using System.Text.RegularExpressions;
using KrushiMitra.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class SubscriptionGateTests
{
    static async Task<HttpClient> SignIn(WebApplicationFactory<Program> f, string who)
    {
        var c = f.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        var email = who == "admin" ? "admin@krushimitra.local" : $"{who}@demo.krushimitra.local";
        Assert.Equal(HttpStatusCode.Redirect, (await Post(c, "/Account/Login", new() { ["Email"] = email, ["Password"] = "Demo@12345" })).StatusCode);
        return c;
    }

    [Fact] public async Task WithoutPlanOnlyPayingAndHelpWorkUntilAPlanIsGiven()
    {
        using var root = new AppFactory();
        using var f = root.WithWebHostBuilder(b => { b.UseSetting("App:RequireSubscription", "true"); b.UseSetting("App:TrialDays", "0"); });
        var vet = await SignIn(f, "vet");
        foreach (var url in new[] { "/Vets/Home", "/VetWork/Create", "/Khata", "/Notifications" })
            Assert.Equal("/Subscription", (await vet.GetAsync(url)).Headers.Location?.ToString());
        var plans = WebUtility.HtmlDecode(await vet.GetStringAsync("/Subscription"));
        Assert.Contains("पशुवैद्य डॉक्टर", plans); Assert.Contains("₹499", plans); Assert.Contains("subscription आवश्यक", plans);
        Assert.Equal(HttpStatusCode.OK, (await vet.GetAsync("/Help")).StatusCode);

        // the farmer demo account has a paid plan
        var farmer = await SignIn(f, "farmer");
        Assert.Equal(HttpStatusCode.OK, (await farmer.GetAsync("/DoctorAccounts")).StatusCode);
        Assert.DoesNotContain("/Visits/New/", await farmer.GetStringAsync("/Vets")); // a vet without a plan is not listed

        var admin = await SignIn(f, "admin");
        var users = await admin.GetStringAsync("/Admin/Users");
        Guid userId, planId;
        using (var s = f.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            userId = (await db.Users.FirstAsync(u => u.Email == "vet@demo.krushimitra.local")).Id;
            planId = (await db.SubscriptionPlans.FirstAsync(p => p.Code == "VET")).Id;
        }
        Assert.Contains(userId.ToString(), users);
        await Post(admin, "/Admin/Users", "/Admin/GrantPlan", new() { ["userId"] = userId.ToString(), ["planId"] = planId.ToString() });
        Assert.Equal(HttpStatusCode.OK, (await vet.GetAsync("/VetWork/Create")).StatusCode);
        Assert.Contains("/Visits/New/", await farmer.GetStringAsync("/Vets"));
    }

    [Fact] public async Task TrialOpensEverythingIncludingPlanFeatures()
    {
        using var root = new AppFactory();
        using var f = root.WithWebHostBuilder(b => { b.UseSetting("App:RequireSubscription", "true"); b.UseSetting("App:TrialDays", "14"); });
        var vet = await SignIn(f, "vet");
        Assert.Equal(HttpStatusCode.OK, (await vet.GetAsync("/VetWork/Create")).StatusCode);
        Assert.Matches(new Regex("trial"), WebUtility.HtmlDecode(await vet.GetStringAsync("/Subscription")));
    }
}
