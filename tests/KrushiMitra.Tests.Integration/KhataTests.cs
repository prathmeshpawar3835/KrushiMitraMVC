using System.Net;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class KhataTests : IClassFixture<AppFactory>
{
    readonly AppFactory _f; public KhataTests(AppFactory f) => _f = f;

    static async Task<string> AddParty(HttpClient c, string name)
    {
        var r = await Post(c, "/Khata", "/Khata/AddParty", new() { ["Name"] = name, ["Phone"] = "9876543210", ["Kind"] = "Customer" });
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode); return r.Headers.Location!.ToString().Split('/').Last();
    }
    static Task<HttpResponseMessage> Entry(HttpClient c, string id, bool gave, string amount, string key) =>
        Post(c, $"/Khata/Party/{id}", "/Khata/AddEntry", new() { ["partyId"] = id, ["gave"] = gave.ToString(), ["amount"] = amount, ["clientRequestId"] = key });

    [Fact] public async Task BalanceDoubleSubmitDeleteRulesAndReminderLinks()
    {
        var c = await Login(_f, "farmer"); var id = await AddParty(c, "Ramesh Udhar");
        await Entry(c, id, true, "1000", "k1"); await Entry(c, id, true, "1000", "k1"); // same request twice
        await Entry(c, id, false, "300", "k2");
        var page = await c.GetStringAsync($"/Khata/Party/{id}");
        Assert.Contains("₹700", WebUtility.HtmlDecode(page)); Assert.Contains("https://wa.me/919876543210", page); Assert.Contains("sms:9876543210", page);
        await Entry(c, id, true, "-5", "k3"); await Entry(c, id, true, "0", "k4");
        Assert.Contains("₹700", WebUtility.HtmlDecode(await c.GetStringAsync($"/Khata/Party/{id}")));
        await Post(c, $"/Khata/Party/{id}", "/Khata/DeleteParty", new() { ["id"] = id }); // unsettled => refused
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync($"/Khata/Party/{id}")).StatusCode);
        await Entry(c, id, false, "700", "k5");
        await Post(c, "/Khata", "/Khata/DeleteParty", new() { ["id"] = id });
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/Khata/Party/{id}")).StatusCode);
    }

    [Fact] public async Task AnotherAccountCannotReadOrWrite_AndWorkerIsDenied()
    {
        var c = await Login(_f, "farmer"); var id = await AddParty(c, "SecretParty");
        var other = await Login(_f, "trader");
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/Khata/Party/{id}")).StatusCode);
        Assert.DoesNotContain("SecretParty", await other.GetStringAsync("/Khata"));
        Assert.Equal(HttpStatusCode.NotFound, (await Post(other, "/Khata", "/Khata/AddEntry", new() { ["partyId"] = id, ["gave"] = "true", ["amount"] = "5" })).StatusCode);
        var w = await Login(_f, "worker"); var r = await w.GetAsync("/Khata"); Assert.Equal(HttpStatusCode.Redirect, r.StatusCode); Assert.Contains("Denied", r.Headers.Location!.ToString());
    }

    [Fact] public async Task SpokenEntryIsOnlyADraft()
    {
        var c = await Login(_f, "shop"); var id = await AddParty(c, "गणेश");
        var r = await Post(c, "/Khata", "/Khata/Speak", new() { ["text"] = "गणेशला ४५० रुपये उधार दिले" });
        var html = await r.Content.ReadAsStringAsync(); Assert.Contains($"value=\"{id}\" selected", html); Assert.Contains("value=\"450\"", html);
        Assert.DoesNotContain("450", await c.GetStringAsync($"/Khata/Party/{id}"));
    }

    [Fact] public async Task NewTablesAreAddedToAnExistingDatabaseWithoutLosingData()
    {
        _ = _f.CreateClient(); using var scope = _f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (db.Database.IsSqlServer()) return; // SQL Server upgrades go through EF migrations instead
        var tenants = await db.Tenants.IgnoreQueryFilters().CountAsync();
        await db.Database.ExecuteSqlRawAsync("DROP TABLE KhataEntries"); await db.Database.ExecuteSqlRawAsync("DROP TABLE KhataParties"); // simulate a pre-khata database
        await DbSeeder.AddMissingTablesAsync(db, "Khata"); await DbSeeder.AddMissingTablesAsync(db, "Khata"); // safe to repeat
        Assert.Equal(0, await db.KhataParties.IgnoreQueryFilters().CountAsync()); Assert.Equal(0, await db.KhataEntries.IgnoreQueryFilters().CountAsync());
        Assert.Equal(tenants, await db.Tenants.IgnoreQueryFilters().CountAsync());
    }
}
