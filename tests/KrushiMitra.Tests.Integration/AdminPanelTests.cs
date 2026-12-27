using System.Net;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class AdminPanelTests
{
    const string Admin = "admin@krushimitra.local";
    static async Task<T> Db<T>(AppFactory f, Func<AppDbContext, Task<T>> q) { using var s = f.Services.CreateScope(); return await q(s.ServiceProvider.GetRequiredService<AppDbContext>()); }
    static async Task<string> Html(HttpClient c, string url) => WebUtility.HtmlDecode(await c.GetStringAsync(url));

    [Fact] public async Task TheAdminHasTheChatButtonAndTheNewPagesButFarmersCannotOpenThem()
    {
        using var f = new AppFactory(); var admin = await Login(f, Admin); var farmer = await Login(f, "farmer");
        Assert.Contains("id=\"chatFab\"", await Html(admin, "/Admin"));
        foreach (var url in new[] { "/Admin/Ai", "/Admin/Message", "/Admin/Plan", "/Admin/Plans", "/Notifications", "/Assistant" })
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(url)).StatusCode);
        foreach (var url in new[] { "/Admin/Ai", "/Admin/Message", "/Admin/Plan" })
            Assert.NotEqual(HttpStatusCode.OK, (await farmer.GetAsync(url)).StatusCode);
    }

    [Fact] public async Task ASavedKeyIsEncryptedNeverShownAndUsedByTheAssistant()
    {
        using var f = new AppFactory(); var admin = await Login(f, Admin);
        const string key = "test-key-not-real-ABCD1234";
        await Post(admin, "/Admin/Ai", "/Admin/AiSave", new() { ["type"] = "Gemini", ["model"] = "gemini-flash-latest", ["baseUrl"] = "", ["apiKey"] = key });
        var stored = await Db(f, d => d.AppSettings.Where(s => s.Key == ApiKeyStore.Ai).Select(s => s.Value).SingleAsync());
        Assert.DoesNotContain(key, stored);
        var page = await Html(admin, "/Admin/Ai");
        Assert.DoesNotContain(key, page); Assert.Contains("••••1234", page);
        using (var s = f.Services.CreateScope()) Assert.Contains(s.ServiceProvider.GetRequiredService<AiProviderChain>().Providers, p => p.Name == "Gemini");
        // a key is never carried over to a different address
        await Post(admin, "/Admin/Ai", "/Admin/AiSave", new() { ["type"] = "OpenAI", ["model"] = "m", ["baseUrl"] = "https://example.com/v1", ["apiKey"] = "" });
        Assert.Null(f.Services.GetRequiredService<ApiKeyStore>().AiProvider()!.ApiKey);
        await Post(admin, "/Admin/Ai", "/Admin/KeyRemove?which=ai", new());
        Assert.Null(f.Services.GetRequiredService<ApiKeyStore>().AiProvider());
    }

    [Fact] public async Task PlansCanBeAddedAndChanged()
    {
        using var f = new AppFactory(); var admin = await Login(f, Admin);
        Dictionary<string, string> Form(string id, string code, string price) => new() { ["Id"] = id, ["Code"] = code, ["Name"] = "Gold", ["Audience"] = "Farmer", ["PriceInr"] = price, ["BillingDays"] = "30", ["IsActive"] = "true" };
        Assert.Equal(HttpStatusCode.Redirect, (await Post(admin, "/Admin/Plan", "/Admin/Plan", Form("", "gold", "199"))).StatusCode);
        var id = await Db(f, d => d.SubscriptionPlans.Where(p => p.Code == "GOLD").Select(p => p.Id).SingleAsync());
        Assert.Equal(HttpStatusCode.Redirect, (await Post(admin, $"/Admin/Plan/{id}", "/Admin/Plan", Form(id.ToString(), "OTHER", "249"))).StatusCode);
        var plan = await Db(f, d => d.SubscriptionPlans.SingleAsync(p => p.Id == id));
        Assert.Equal((249m, "GOLD"), (plan.PriceInr, plan.Code));
        Assert.Equal(HttpStatusCode.OK, (await Post(admin, "/Admin/Plan", "/Admin/Plan", Form("", "GOLD", "1"))).StatusCode); // same code refused
        var free = await Db(f, d => d.SubscriptionPlans.Where(p => p.Code == "FREE").Select(p => p.Id).SingleAsync());
        Assert.Equal(HttpStatusCode.OK, (await Post(admin, $"/Admin/Plan/{free}", "/Admin/Plan", Form(free.ToString(), "FREE", "10"))).StatusCode);
    }

    [Fact] public async Task TheAdminIsToldAboutEachRegistration()
    {
        using var f = new AppFactory(); var c = New(f);
        var res = await Post(c, "/Account/Register", "/Account/Register", new() { ["AccountType"] = "Farmer", ["FullName"] = "Navin Shetkari", ["Phone"] = Mobile(), ["Password"] = "Abcd@12345", ["Consent"] = "true", ["District"] = "Pune" });
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        var admin = await Login(f, Admin);
        Assert.Contains("Navin Shetkari", await Html(admin, "/Notifications"));
    }

    [Fact] public async Task AMessageReachesEveryFarmerOnce()
    {
        using var f = new AppFactory(); var admin = await Login(f, Admin); var farmer = await Login(f, "farmer");
        var once = Guid.NewGuid();
        for (var i = 0; i < 2; i++)
            await Post(admin, "/Admin/Message", "/Admin/Message", new() { ["once"] = once.ToString(), ["title"] = "पाऊस सूचना", ["body"] = "उद्या फवारणी टाळा", ["district"] = "" });
        var key = $"msg:{once:N}";
        var tenants = await Db(f, d => d.Notifications.IgnoreQueryFilters().Where(n => n.DedupeKey == key).Select(n => n.TenantId).ToListAsync());
        Assert.NotEmpty(tenants); Assert.Equal(tenants.Count, tenants.Distinct().Count());
        Assert.Contains("उद्या फवारणी टाळा", await Html(farmer, "/Notifications"));
        Assert.Contains("पाऊस सूचना", await Html(admin, "/Admin/Message"));
    }
}
