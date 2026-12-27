using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

/// <summary>A plan as the admin edits it.</summary>
public class PlanVm
{
    public Guid? Id { get; set; }
    public string? Code { get; set; }
    public string? Name { get; set; }
    public TenantKind Audience { get; set; } = TenantKind.Farmer;
    public decimal PriceInr { get; set; }
    public int BillingDays { get; set; } = 365;
    public int GraceDays { get; set; } = 7;
    public int MaxFarms { get; set; } = 1;
    public int MaxPlots { get; set; } = 1;
    public int MaxUsers { get; set; } = 1;
    public int AiRequestsPerMonth { get; set; }
    public int StorageMb { get; set; } = 100;
    public bool VoiceEntry { get; set; }
    public bool Weather { get; set; }
    public bool MarketPrices { get; set; }
    public bool AdvancedReports { get; set; }
    public bool Livestock { get; set; }
    public bool IsActive { get; set; } = true;
}

public partial class AdminController
{
    // ---- subscription plans ----

    [HttpGet, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> Plan(Guid? id)
    {
        if (id == null) return View(new PlanVm());
        var p = await db.SubscriptionPlans.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id); if (p == null) return NotFound();
        return View(new PlanVm { Id = p.Id, Code = p.Code, Name = p.Name, Audience = p.Audience, PriceInr = p.PriceInr, BillingDays = p.BillingDays, GraceDays = p.GraceDays, MaxFarms = p.MaxFarms, MaxPlots = p.MaxPlots, MaxUsers = p.MaxUsers,
            AiRequestsPerMonth = p.AiRequestsPerMonth, StorageMb = p.StorageMb, VoiceEntry = p.VoiceEntry, Weather = p.Weather, MarketPrices = p.MarketPrices, AdvancedReports = p.AdvancedReports, Livestock = p.Livestock, IsActive = p.IsActive });
    }

    [HttpPost, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> Plan(PlanVm m)
    {
        var plan = m.Id == null ? null : await db.SubscriptionPlans.FirstOrDefaultAsync(x => x.Id == m.Id);
        if (m.Id != null && plan == null) return NotFound();
        var code = (plan?.Code ?? m.Code ?? "").Trim().ToUpperInvariant(); // fixed once created: the app looks plans up by it
        var name = (m.Name ?? "").Trim();
        if (code.Length is 0 or > 20 || !code.All(char.IsAsciiLetterOrDigit) || name.Length is 0 or > 60 || !Enum.IsDefined(m.Audience) || m.PriceInr is < 0 or > 1_000_000 || m.BillingDays is < 1 or > 36500
            || m.GraceDays is < 0 or > 90 || new[] { m.MaxFarms, m.MaxPlots, m.MaxUsers, m.AiRequestsPerMonth, m.StorageMb }.Any(n => n is < 0 or > 1_000_000)) ModelState.AddModelError("", "Val.Invalid");
        if (plan == null && await db.SubscriptionPlans.IgnoreQueryFilters().AnyAsync(p => p.Code == code)) ModelState.AddModelError("", "Plan.CodeUsed");
        if (code == "FREE" && (m.PriceInr != 0 || !m.IsActive)) ModelState.AddModelError("", "Plan.FreeFixed");
        if (!ModelState.IsValid) return View(m);
        if (plan == null) db.SubscriptionPlans.Add(plan = new SubscriptionPlan { Code = code });
        (plan.Name, plan.Audience, plan.PriceInr, plan.BillingDays, plan.GraceDays, plan.MaxFarms, plan.MaxPlots, plan.MaxUsers, plan.AiRequestsPerMonth, plan.StorageMb) =
            (name, m.Audience, m.PriceInr, m.BillingDays, m.GraceDays, m.MaxFarms, m.MaxPlots, m.MaxUsers, m.AiRequestsPerMonth, m.StorageMb);
        (plan.VoiceEntry, plan.Weather, plan.MarketPrices, plan.AdvancedReports, plan.Livestock, plan.IsActive) = (m.VoiceEntry, m.Weather, m.MarketPrices, m.AdvancedReports, m.Livestock, m.IsActive);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Plans));
    }

    // ---- API keys ----

    [HttpGet, HasPermission(Modules.Admin, "Manage")]
    public IActionResult Ai([FromServices] ApiKeyStore keys)
    {
        var p = keys.AiProvider(); var market = keys.MarketKey();
        ViewBag.Provider = p == null ? null : new AiProviderOptions { Type = p.Type, Model = p.Model, BaseUrl = p.BaseUrl }; // never the key itself
        ViewBag.AiEnd = End(p?.ApiKey); ViewBag.MarketEnd = End(market);
        return View();
        static string? End(string? key) => string.IsNullOrEmpty(key) ? null : "••••" + (key.Length > 8 ? key[^4..] : "");
    }

    [HttpPost, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> AiSave([FromServices] ApiKeyStore keys, string? type, string? model, string? baseUrl, string? apiKey)
    {
        type = type == "Gemini" ? "Gemini" : "OpenAI"; model = model?.Trim() ?? ""; baseUrl = baseUrl?.Trim() ?? ""; apiKey = apiKey?.Trim();
        var old = keys.AiProvider();
        // an empty key box keeps the saved key, but only for the same service: a key is never sent to a new address
        if (string.IsNullOrEmpty(apiKey) && old != null && old.Type == type && old.BaseUrl == baseUrl) apiKey = old.ApiKey;
        var address = baseUrl == "" || (Uri.TryCreate(baseUrl, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || (u.Scheme == Uri.UriSchemeHttp && u.IsLoopback)));
        if (model.Length is 0 or > 100 || apiKey?.Length > 500 || !address || (type == "Gemini" ? string.IsNullOrEmpty(apiKey) : baseUrl == "")) TempData["Err"] = "Ai.Invalid";
        else { await keys.SaveAsync(ApiKeyStore.Ai, System.Text.Json.JsonSerializer.Serialize(new AiProviderOptions { Name = type == "Gemini" ? "Gemini" : "AI", Type = type, Model = model, BaseUrl = baseUrl, ApiKey = apiKey })); TempData["Ok"] = "Common.Saved"; }
        return RedirectToAction(nameof(Ai));
    }

    [HttpPost, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> AiTest([FromServices] AiProviderChain chain)
    {
        if (!chain.IsConfigured) TempData["Err"] = "Ai.None";
        else
        {
            var r = await chain.CompleteAsync(new AiRequest("Reply with the single word OK.", "Test"), HttpContext.RequestAborted);
            if (r.Ok) TempData["Ok"] = "Ai.Works"; else { TempData["Err"] = "Ai.Failed"; TempData["Why"] = r.Error; }
        }
        return RedirectToAction(nameof(Ai));
    }

    [HttpPost, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> MarketKey([FromServices] ApiKeyStore keys, string? apiKey)
    {
        apiKey = apiKey?.Trim();
        if (string.IsNullOrEmpty(apiKey) || apiKey.Length > 500) TempData["Err"] = "Ai.Invalid";
        else { await keys.SaveAsync(ApiKeyStore.Market, apiKey); TempData["Ok"] = "Common.Saved"; }
        return RedirectToAction(nameof(Ai));
    }

    [HttpPost, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> KeyRemove([FromServices] ApiKeyStore keys, string which)
    {
        await keys.SaveAsync(which == "market" ? ApiKeyStore.Market : ApiKeyStore.Ai, null);
        return RedirectToAction(nameof(Ai));
    }

    // ---- one message to all farmers ----

    record Farmer(Guid TenantId, string? Language, string? District);

    /// <summary>One person per farm account.</summary>
    async Task<List<Farmer>> FarmersAsync()
    {
        var farms = db.Tenants.IgnoreQueryFilters().Where(t => t.Kind == TenantKind.Farmer && !t.IsDeleted).Select(t => t.Id);
        var people = await db.Users.AsNoTracking().Where(u => !u.IsDeleted && farms.Contains(u.TenantId)).Select(u => new { u.TenantId, u.Language, u.District }).ToListAsync();
        return people.GroupBy(u => u.TenantId).Select(g => new Farmer(g.Key, g.First().Language, g.First().District)).ToList();
    }

    static bool InDistrict(Farmer f, string? district) => district == null || string.Equals(f.District?.Trim(), district, StringComparison.OrdinalIgnoreCase);

    [HttpGet, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> Message()
    {
        var sent = await db.Notifications.IgnoreQueryFilters().Where(n => n.DedupeKey != null && n.DedupeKey.StartsWith("msg:")).Select(n => new { n.DedupeKey, n.Title, n.Body, n.CreatedAtUtc }).ToListAsync();
        ViewBag.Sent = sent.GroupBy(n => n.DedupeKey).Select(g => (g.First().Title, g.First().Body, When: IndiaTime.FromUtc(g.First().CreatedAtUtc), Count: g.Count())).OrderByDescending(x => x.When).Take(20).ToList();
        ViewBag.Farmers = (await FarmersAsync()).Count;
        return View();
    }

    [HttpPost, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> Message(Guid once, string? title, string? body, string? district)
    {
        title = title?.Trim(); body = body?.Trim(); district = string.IsNullOrWhiteSpace(district) ? null : district.Trim();
        if (once == Guid.Empty || string.IsNullOrEmpty(title) || title.Length > 100 || string.IsNullOrEmpty(body) || body.Length > 500 || district?.Length > 60) { TempData["Err"] = "Val.Invalid"; return RedirectToAction(nameof(Message)); }
        var key = $"msg:{once:N}"; // the form carries it, so pressing send twice does not send twice
        var had = (await db.Notifications.IgnoreQueryFilters().Where(n => n.DedupeKey == key).Select(n => n.TenantId).ToListAsync()).ToHashSet();
        var to = (await FarmersAsync()).Where(f => !had.Contains(f.TenantId) && InDistrict(f, district)).ToList();
        foreach (var f in to) db.Notifications.Add(new Notification { TenantId = f.TenantId, Title = title, Body = body, Kind = "info", DedupeKey = key });
        await db.SaveChangesAsync(); // phones are told by the reminder worker, within a few minutes and never at night
        TempData["Farmers"] = to.Count;
        return RedirectToAction(nameof(Message));
    }
}
