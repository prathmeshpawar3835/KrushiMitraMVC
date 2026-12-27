using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Caching.Memory;

namespace KrushiMitra.Web.Services;

public record MandiPrice(string State, string District, string Market, string Commodity, string Variety, DateTime Date, decimal MinPrice, decimal MaxPrice, decimal ModalPrice);
public record MarketResult(bool Configured, bool Ok, List<MandiPrice> Rows, DateTime FetchedUtc, string? Error = null);

/// <summary>Daily mandi prices from the Government of India Open Data Platform (data.gov.in "Current daily price of various commodities from various markets"). Needs an API key (MarketData:ApiKey); without one nothing is shown, never invented. Prices are Rs per quintal.</summary>
public class MarketDataService(IHttpClientFactory f, IMemoryCache cache, IConfiguration cfg, ILogger<MarketDataService> log, ApiKeyStore keys)
{
    const string Resource = "9ef84268-d588-465a-a308-a864a43d0070";
    string? ApiKey => keys.MarketKey() ?? cfg["MarketData:ApiKey"];
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);

    public async Task<MarketResult> GetAsync(string? commodity, string? state, CancellationToken ct = default)
    {
        if (!IsConfigured) return new(false, false, new(), DateTime.UtcNow);
        var key = $"mkt:{commodity?.ToLowerInvariant()}:{state?.ToLowerInvariant()}";
        if (cache.TryGetValue(key, out MarketResult? hit) && hit != null) return hit;
        try
        {
            var url = $"https://api.data.gov.in/resource/{Resource}?format=json&limit=100&api-key={Uri.EscapeDataString(ApiKey!)}"
                + (string.IsNullOrWhiteSpace(commodity) ? "" : $"&filters[commodity]={Uri.EscapeDataString(commodity)}") + (string.IsNullOrWhiteSpace(state) ? "" : $"&filters[state]={Uri.EscapeDataString(state)}");
            using var r = await f.CreateClient("market").GetAsync(url, ct);
            if (!r.IsSuccessStatusCode) return new(true, false, new(), DateTime.UtcNow, $"HTTP {(int)r.StatusCode}"); // status only: the URL holds the key and is never logged
            var res = Parse(await r.Content.ReadAsStringAsync(ct)); if (res.Ok) cache.Set(key, res, TimeSpan.FromHours(1)); return res;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { log.LogWarning("Market fetch failed: {T}", e.GetType().Name); return new(true, false, new(), DateTime.UtcNow, "unavailable"); }
    }

    static decimal D(JsonNode? n) => decimal.TryParse(n?.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : 0;
    public static MarketResult Parse(string json)
    {
        try
        {
            var recs = JsonNode.Parse(json)?["records"]?.AsArray(); if (recs == null) return new(true, false, new(), DateTime.UtcNow, "bad response");
            var rows = recs.Select(x => new MandiPrice(x?["state"]?.ToString() ?? "", x?["district"]?.ToString() ?? "", x?["market"]?.ToString() ?? "", x?["commodity"]?.ToString() ?? "", x?["variety"]?.ToString() ?? "",
                DateTime.TryParseExact(x?["arrival_date"]?.ToString(), new[] { "dd/MM/yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : DateTime.MinValue, D(x?["min_price"]), D(x?["max_price"]), D(x?["modal_price"]))).Where(p => p.ModalPrice > 0).ToList();
            return new(true, true, rows, DateTime.UtcNow);
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or InvalidOperationException) { return new(true, false, new(), DateTime.UtcNow, "bad response"); }
    }
}
