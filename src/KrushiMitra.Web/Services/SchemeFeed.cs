using System.Xml;
using System.Xml.Linq;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Services;

/// <summary>Brings farm news from official government feeds into a waiting list. Nothing here is shown to a farmer:
/// each entry stays switched off until the administrator has read the source and pressed send.
/// Titles and links are stored exactly as published; no text is written or guessed.</summary>
public class SchemeFeedService(AppDbContext db, IHttpClientFactory http, IConfiguration cfg, ILogger<SchemeFeedService> log)
{
    public const string Source = "PIB";
    static readonly string[] DefaultFeeds = { "https://www.pib.gov.in/RssMain.aspx?ModId=6&Lang=1&Regid=3" };
    static readonly string[] Words = { "किसान", "कृषि", "कृषक", "शेतकरी", "कृषी", "पशुपालन", "पशुधन", "डेयरी", "फसल", "सिंचाई", "उर्वरक", "बागवानी", "मत्स्य", "farmer", "agricultur", "crop", "dairy", "livestock", "irrigation", "fertili" };

    /// <summary>Entries whose title is about farming and whose link is a government page.</summary>
    public static List<(string Title, string Link)> Read(string xml)
    {
        using var reader = XmlReader.Create(new StringReader(xml.TrimStart('\uFEFF')), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(reader).Descendants("item")
            .Select(i => (Title: ((string?)i.Element("title"))?.Trim() ?? "", Link: ((string?)i.Element("link"))?.Trim() ?? ""))
            .Where(i => i.Title != "" && Words.Any(w => i.Title.Contains(w, StringComparison.OrdinalIgnoreCase)) && Official(i.Link)).ToList();
    }

    static bool Official(string link) => link.Length <= 300 && Uri.TryCreate(link, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps
        && (u.Host.EndsWith(".gov.in", StringComparison.OrdinalIgnoreCase) || u.Host.EndsWith(".nic.in", StringComparison.OrdinalIgnoreCase));

    /// <summary>How many new entries are waiting now, or null when no feed could be read.</summary>
    public async Task<int?> FetchAsync(CancellationToken ct = default)
    {
        var feeds = cfg.GetSection("Schemes:Feeds").Get<string[]>() is { Length: > 0 } set ? set : DefaultFeeds;
        var reached = false; var added = 0;
        foreach (var feed in feeds)
        {
            try
            {
                var client = http.CreateClient("schemes");
                var items = Read(await client.GetStringAsync(feed, ct)); reached = true;
                foreach (var (title, link) in items.DistinctBy(i => i.Link))
                {
                    // also the ones the administrator threw away: they must not come back
                    if (await db.GovSchemes.IgnoreQueryFilters().AnyAsync(g => g.OfficialUrl == link, ct)) continue;
                    db.GovSchemes.Add(new GovScheme { Name = title[..Math.Min(title.Length, 200)], Department = Source, OfficialUrl = link, IsActive = false, LastUpdated = IndiaTime.Now.Date });
                    added++;
                }
                await db.SaveChangesAsync(ct);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or XmlException && !ct.IsCancellationRequested) { log.LogWarning("Scheme feed could not be read: {Reason}", e.Message); }
        }
        return reached ? added : null;
    }
}
