using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Services;

/// <summary>Resolves a tenant's active plan (incl. grace period) and checks limits/features.</summary>
public class PlanService(AppDbContext db, IConfiguration cfg)
{
    public async Task<SubscriptionPlan?> GetPlanAsync(Guid tenantId)
    {
        var now = DateTime.UtcNow;
        var subs = await db.TenantSubscriptions.IgnoreQueryFilters().Include(s => s.Plan).Where(s => s.TenantId == tenantId && !s.IsDeleted).ToListAsync();
        var active = subs.Where(s => s.Plan != null && s.EndUtc.AddDays(s.Plan.GraceDays) >= now).OrderByDescending(s => s.Plan!.PriceInr).FirstOrDefault();
        if (Required && !(active?.Plan?.PriceInr > 0) && await TrialEndsAsync(tenantId) >= now)
        {
            // a trial has every feature, with the limits of the smallest paid plan for this kind of account
            var kind = await db.Tenants.IgnoreQueryFilters().Where(t => t.Id == tenantId).Select(t => t.Kind).FirstAsync();
            var paid = (await db.SubscriptionPlans.Where(p => p.Audience == kind && p.IsActive).ToListAsync()).Where(p => p.PriceInr > 0).OrderBy(p => p.PriceInr).FirstOrDefault();
            if (paid != null) return paid;
        }
        return active?.Plan ?? await db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Code == "FREE");
    }

    /// <summary>App:RequireSubscription: nothing but paying, help and privacy works without a paid plan or a trial.</summary>
    public bool Required => cfg.GetValue("App:RequireSubscription", false);

    public async Task<DateTime> TrialEndsAsync(Guid tenantId) =>
        (await db.Tenants.IgnoreQueryFilters().Where(t => t.Id == tenantId).Select(t => t.CreatedAtUtc).FirstOrDefaultAsync()).AddDays(Math.Clamp(cfg.GetValue("App:TrialDays", 14), 0, 365));

    public async Task<bool> HasPaidAsync(Guid tenantId)
    {
        var now = DateTime.UtcNow;
        return (await db.TenantSubscriptions.IgnoreQueryFilters().Include(s => s.Plan).Where(s => s.TenantId == tenantId && !s.IsDeleted).ToListAsync()).Any(s => s.Plan?.PriceInr > 0 && s.EndUtc.AddDays(s.Plan.GraceDays) >= now);
    }

    public async Task<bool> HasAccessAsync(Guid tenantId) =>
        !Required || await HasPaidAsync(tenantId) || await TrialEndsAsync(tenantId) >= DateTime.UtcNow;

    public async Task<bool> HasFeatureAsync(Guid tenantId, string feature)
    {
        var p = await GetPlanAsync(tenantId); if (p == null) return false;
        return feature switch { "Livestock" => p.Livestock, "Voice" => p.VoiceEntry, "Weather" => p.Weather, "Market" => p.MarketPrices, "AdvancedReports" => p.AdvancedReports, _ => true };
    }
}
