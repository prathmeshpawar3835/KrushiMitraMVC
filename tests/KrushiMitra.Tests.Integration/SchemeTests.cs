using System.Net;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class SchemeTests
{
    static async Task<T> Db<T>(AppFactory f, Func<AppDbContext, Task<T>> q) { using var s = f.Services.CreateScope(); return await q(s.ServiceProvider.GetRequiredService<AppDbContext>()); }

    [Fact] public void OnlyFarmNewsWithAGovernmentLinkIsTaken()
    {
        var items = SchemeFeedService.Read("\uFEFF<?xml version=\"1.0\"?><rss><channel>" +
            "<item><title>किसान क्रेडिट कार्ड की नई सुविधा</title><link>https://pib.gov.in/a</link></item>" +
            "<item><title>खेल समाचार</title><link>https://pib.gov.in/b</link></item>" +
            "<item><title>Farmer offer</title><link>https://example.com/c</link></item>" +
            "<item><title>Crop insurance</title><link>javascript:alert(1)</link></item></channel></rss>");
        Assert.Equal("https://pib.gov.in/a", Assert.Single(items).Link);
    }

    [Fact] public async Task AWaitingSchemeReachesFarmersOnlyAfterTheAdminSendsItAndOnlyOnce()
    {
        using var f = new AppFactory(); var farmer = await Login(f, "farmer"); var admin = await Login(f, "admin@krushimitra.local");
        var id = await Db(f, async d => { var g = new GovScheme { Name = "किसान योजना (तपासणी)", Department = "PIB", OfficialUrl = "https://pib.gov.in/x", IsActive = false }; d.GovSchemes.Add(g); await d.SaveChangesAsync(); return g.Id; });
        Assert.DoesNotContain("किसान योजना (तपासणी)", WebUtility.HtmlDecode(await farmer.GetStringAsync("/m/schemes")));
        Assert.Contains("किसान योजना (तपासणी)", WebUtility.HtmlDecode(await admin.GetStringAsync("/Admin/Schemes")));
        Assert.NotEqual(HttpStatusCode.OK, (await farmer.GetAsync("/Admin/Schemes")).StatusCode);

        for (var i = 0; i < 2; i++)
            Assert.Equal(HttpStatusCode.Redirect, (await Post(admin, "/Admin/Schemes", $"/Admin/SchemeSend/{id}", new() { ["name"] = "पीक विमा योजना", ["description"] = "", ["deadline"] = "", ["district"] = "" })).StatusCode);
        var key = $"scheme:{id}:new";
        var notes = await Db(f, d => d.Notifications.IgnoreQueryFilters().Where(n => n.DedupeKey == key).ToListAsync());
        Assert.NotEmpty(notes); Assert.Equal(notes.Count, notes.Select(n => n.TenantId).Distinct().Count());
        Assert.Contains("पीक विमा योजना", WebUtility.HtmlDecode(await farmer.GetStringAsync("/Notifications")));
        Assert.Contains("पीक विमा योजना", WebUtility.HtmlDecode(await farmer.GetStringAsync("/m/schemes")));

        await Post(admin, "/Admin/Schemes", $"/Admin/SchemeRemove/{id}", new());
        Assert.False(await Db(f, d => d.GovSchemes.AnyAsync(g => g.Id == id)));
        Assert.True(await Db(f, d => d.GovSchemes.IgnoreQueryFilters().AnyAsync(g => g.Id == id))); // so the feed does not bring it back
    }
}
