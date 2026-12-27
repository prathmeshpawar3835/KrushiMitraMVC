using System.Globalization;
using System.Text.Json.Nodes;
using KrushiMitra.Application.Calculators;
using Microsoft.Extensions.Caching.Memory;

namespace KrushiMitra.Web.Services;

public record WeatherResult(bool Ok, List<DayForecast> Days, DateTime FetchedUtc, string? Error = null);

/// <summary>Open-Meteo (no API key). Failures return Ok=false: we never invent weather. Cached 30 min per rounded coordinate.</summary>
public class WeatherService(IHttpClientFactory f, IMemoryCache cache, ILogger<WeatherService> log)
{
    public async Task<WeatherResult> GetAsync(double lat, double lon, CancellationToken ct = default)
    {
        var key = $"wx:{Math.Round(lat, 2).ToString(CultureInfo.InvariantCulture)}:{Math.Round(lon, 2).ToString(CultureInfo.InvariantCulture)}";
        if (cache.TryGetValue(key, out WeatherResult? hit) && hit != null) return hit;
        try
        {
            var url = string.Format(CultureInfo.InvariantCulture, "https://api.open-meteo.com/v1/forecast?latitude={0:0.####}&longitude={1:0.####}&daily=temperature_2m_max,temperature_2m_min,precipitation_sum,precipitation_probability_max,wind_speed_10m_max&timezone=auto&forecast_days=7", lat, lon);
            using var r = await f.CreateClient("weather").GetAsync(url, ct);
            if (!r.IsSuccessStatusCode) return new(false, new(), DateTime.UtcNow, $"HTTP {(int)r.StatusCode}");
            var res = Parse(await r.Content.ReadAsStringAsync(ct)); if (res.Ok) cache.Set(key, res, TimeSpan.FromMinutes(30)); return res;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { log.LogWarning("Weather fetch failed: {T}", e.GetType().Name); return new(false, new(), DateTime.UtcNow, "unavailable"); }
    }

    public static WeatherResult Parse(string json)
    {
        try
        {
            var d = JsonNode.Parse(json)?["daily"]; var t = d?["time"]?.AsArray(); if (d == null || t == null) return new(false, new(), DateTime.UtcNow, "bad response");
            decimal N(string k, int i) => d[k]?[i]?.GetValue<decimal?>() ?? 0;
            var days = Enumerable.Range(0, t.Count).Select(i => new DayForecast(DateTime.Parse(t[i]!.GetValue<string>(), CultureInfo.InvariantCulture), N("temperature_2m_max", i), N("temperature_2m_min", i), N("precipitation_sum", i), (int)N("precipitation_probability_max", i), N("wind_speed_10m_max", i))).ToList();
            return new(days.Count > 0, days, DateTime.UtcNow);
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or FormatException or InvalidOperationException) { return new(false, new(), DateTime.UtcNow, "bad response"); }
    }
}
