using System.Net;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class ThemeTests
{
    static Dictionary<string, string> Form(string primary) => new()
    {
        ["Primary"] = primary, ["Side1"] = "#000000", ["Side2"] = "#111111", ["Background"] = "#000000", ["Card"] = "#111111", ["Text"] = "#eeeeee",
        ["Font"] = "serif", ["Scale"] = "110", ["Radius"] = "4", ["Density"] = "compact", ["Menu"] = "right", ["motionOff"] = "true"
    };

    [Fact] public async Task ThemeIsPerUserRejectsBadValuesAndResets()
    {
        using var f = new AppFactory(); var farmer = await Login(f, "farmer"); var vet = await Login(f, "vet");
        // no theme chosen: none of the theme switches may be on the page, or the default look breaks
        foreach (var html in new[] { await farmer.GetStringAsync("/Theme"), await f.CreateClient().GetStringAsync("/Account/Login") })
        {
            var tag = System.Text.RegularExpressions.Regex.Match(html, "<html[^>]*>").Value;
            Assert.DoesNotContain("data-custom", tag); Assert.DoesNotContain("data-still", tag); Assert.Contains("data-theme=\"light\"", tag);
        }
        await Post(farmer, "/Theme", "/Theme/Save", Form("#ff0000"));
        var page = await farmer.GetStringAsync("/Theme");
        Assert.Contains("--u-primary:#ff0000", page); Assert.Contains("data-menu=\"right\"", page); Assert.Contains("data-theme=\"dark\"", page); Assert.Contains("--u-scale:1.1", page);
        Assert.DoesNotContain("--u-primary", await vet.GetStringAsync("/Theme")); // only the one who chose it

        await Post(farmer, "/Theme", "/Theme/Save", Form("#fff;}body{display:none"));
        page = await farmer.GetStringAsync("/Theme");
        Assert.Contains("--u-primary:#ff0000", page); Assert.DoesNotContain("display:none}", page);

        await Post(farmer, "/Theme", "/Theme/Reset", new());
        Assert.DoesNotContain("--u-primary", await farmer.GetStringAsync("/Theme"));
    }
}
