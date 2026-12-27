using System.Net;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class ProfileTests
{
    [Theory]
    [InlineData("farmer", "9000000001")]
    [InlineData("vet", "9000000007")]
    [InlineData("admin@krushimitra.local", null)]
    public async Task EveryLoginSeesWhoIsSignedInAndOnlyTheirOwnDetails(string who, string? phone)
    {
        using var f = new AppFactory(); var c = await Login(f, who);
        var page = WebUtility.HtmlDecode(await c.GetStringAsync("/Profile"));
        Assert.True(page.Contains("माझी प्रोफाईल") || page.Contains("My profile")); Assert.Contains("href=\"/Profile\"", page); // the admin reads in English
        if (phone != null) Assert.Contains(phone, page);
        Assert.DoesNotContain(phone == "9000000001" ? "9000000007" : "9000000001", page);
        Assert.Contains("class=\"mebtn\"", await c.GetStringAsync("/Help"));
    }
}
