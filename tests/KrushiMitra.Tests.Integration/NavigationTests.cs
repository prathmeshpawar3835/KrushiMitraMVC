using System.Net;
using System.Text.RegularExpressions;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class NavigationTests : IClassFixture<AppFactory>
{
    readonly AppFactory _f; public NavigationTests(AppFactory f) => _f = f;

    /// <summary>Every menu link and every same-site button link a user is shown must lead to a working page, never a 404/500 or "access denied".</summary>
    [Theory]
    [InlineData("farmer")] [InlineData("worker")] [InlineData("shop")] [InlineData("trader")] [InlineData("expert")] [InlineData("equip")] [InlineData("vet")] [InlineData("admin@krushimitra.local")]
    public async Task EveryLinkShownInTheMenuAndPagesWorks(string who)
    {
        var c = await Login(_f, who);
        var start = await Follow(c, "/");
        var menu = Links(Regex.Match(start.Html, "<aside.*?</aside>", RegexOptions.Singleline).Value);
        Assert.NotEmpty(menu);
        var seen = new HashSet<string>(); var broken = new List<string>();
        foreach (var url in menu)
        {
            var page = await Follow(c, url);
            if (page.Status != HttpStatusCode.OK || page.Url.Contains("Denied")) { broken.Add($"{url} -> {(int)page.Status} {page.Url}"); continue; }
            var body = Regex.Match(page.Html, "<main.*?</main>", RegexOptions.Singleline).Value;
            foreach (var link in Links(body).Where(l => !l.Contains("/Download") && seen.Add(l)))
            {
                var sub = await Follow(c, link);
                if (sub.Status != HttpStatusCode.OK || sub.Url.Contains("Denied")) broken.Add($"{url}: {link} -> {(int)sub.Status} {sub.Url}");
            }
        }
        Assert.True(broken.Count == 0, who + " broken links:\n" + string.Join("\n", broken));
    }

    static IEnumerable<string> Links(string html) => Regex.Matches(html, "<a [^>]*href=\"(/[^\"#]*)\"").Select(m => WebUtility.HtmlDecode(m.Groups[1].Value)).Distinct().ToList();

    static async Task<(HttpStatusCode Status, string Url, string Html)> Follow(HttpClient c, string url)
    {
        for (var i = 0; i < 4; i++)
        {
            var r = await c.GetAsync(url);
            if (r.StatusCode == HttpStatusCode.Redirect) { var l = r.Headers.Location!; url = l.IsAbsoluteUri ? l.PathAndQuery : l.ToString(); continue; }
            return (r.StatusCode, url, await r.Content.ReadAsStringAsync());
        }
        return (HttpStatusCode.LoopDetected, url, "");
    }
}
