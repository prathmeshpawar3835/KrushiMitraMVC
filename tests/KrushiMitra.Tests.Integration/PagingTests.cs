using System.Net;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Http;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class PagingTests
{
    [Theory]
    [InlineData("", 25, 0)]
    [InlineData("?page=3", 10, 50)]
    [InlineData("?page=999", 10, 50)]   // past the end: the last page
    [InlineData("?page=-4", 25, 0)]
    [InlineData("?page=abc", 25, 0)]
    [InlineData("?all=1", 60, 0)]
    public void ShowsOneScreenfulAndNeverFails(string query, int count, int first)
    {
        var ctx = new DefaultHttpContext(); ctx.Request.QueryString = new QueryString(query);
        var rows = Enumerable.Range(0, 60).Paged(ctx);
        Assert.Equal(count, rows.Count); Assert.Equal(first, rows[0]);
    }

    [Fact] public async Task LongListGetsPagesAndTotalsStillCoverEverything()
    {
        using var f = new AppFactory(); var c = New(f);
        await Post(c, "/Account/Register", new() { ["FullName"] = "Page Dairy", ["Email"] = $"p{Guid.NewGuid():N}@t.local", ["Phone"] = Mobile(), ["Password"] = "Passw0rd!x", ["Consent"] = "true", ["AccountType"] = "Dairy", ["BusinessName"] = "Page Dairy" });
        for (var i = 1; i <= 30; i++) await Post(c, "/Dairy/Expenses", "/Dairy/AddExpense", new() { ["kind"] = "Other", ["amount"] = "10", ["note"] = $"row{i:00}" });
        var one = await c.GetStringAsync("/Dairy/Expenses");
        var two = await c.GetStringAsync("/Dairy/Expenses?page=2");
        Assert.Contains("class=\"quick pager\"", one); Assert.Contains("1 / 2", one); Assert.Contains("row30", one); Assert.DoesNotContain("row05", one);
        Assert.Contains("row05", two); Assert.DoesNotContain("row30", two);
        var all = await c.GetStringAsync("/Dairy/Expenses?all=1"); Assert.Contains("row05", all); Assert.Contains("row30", all);
        Assert.Contains("300", await c.GetStringAsync("/Dairy/Reports"));
    }

    [Fact] public async Task UdhariPagesKeepTheRunningBalanceAndTheTotals()
    {
        using var f = new AppFactory(); var c = await Login(f, "farmer");
        var added = await Post(c, "/Khata", "/Khata/AddParty", new() { ["Name"] = "Paged Party", ["Kind"] = "Customer" });
        var url = added.Headers.Location!.ToString(); var id = url.Split('/').Last();
        for (var i = 1; i <= 30; i++) await Post(c, url, "/Khata/AddEntry", new() { ["partyId"] = id, ["gave"] = "true", ["amount"] = "10.10", ["note"] = $"row{i:00}" });
        await Post(c, url, "/Khata/AddEntry", new() { ["partyId"] = id, ["gave"] = "false", ["amount"] = "3", ["note"] = "back" });
        var one = WebUtility.HtmlDecode(await c.GetStringAsync(url)); var two = WebUtility.HtmlDecode(await c.GetStringAsync(url + "?page=2"));
        Assert.Contains("1 / 2", one); Assert.Contains("back", one); Assert.DoesNotContain("row02", one); Assert.Contains("₹300", one);
        Assert.Contains("row02", two); Assert.Contains("₹20", two); // the balance after the second entry, on the older page
        Assert.Contains("₹300", WebUtility.HtmlDecode(await c.GetStringAsync("/Khata")));
    }

    [Fact] public async Task StylesAreCompressedButPagesAreNot()
    {
        using var f = new AppFactory(); var c = New(f);
        async Task<HttpResponseMessage> Get(string url) { var r = new HttpRequestMessage(HttpMethod.Get, url); r.Headers.Add("Accept-Encoding", "br"); return await c.SendAsync(r); }
        Assert.Contains("br", (await Get("/css/site.css")).Content.Headers.ContentEncoding);
        var page = await Get("/Account/Login"); Assert.Equal(HttpStatusCode.OK, page.StatusCode); Assert.Empty(page.Content.Headers.ContentEncoding);
    }
}
