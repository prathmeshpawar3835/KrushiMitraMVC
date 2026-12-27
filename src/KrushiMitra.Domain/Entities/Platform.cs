using KrushiMitra.Domain.Common;

namespace KrushiMitra.Domain.Entities;

public class SubscriptionPlan : BaseEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public TenantKind Audience { get; set; } = TenantKind.Farmer;
    public decimal PriceInr { get; set; }
    public int BillingDays { get; set; } = 365;
    public int TrialDays { get; set; }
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

public class TenantSubscription : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid PlanId { get; set; }
    public SubscriptionPlan? Plan { get; set; }
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;
    public DateTime StartUtc { get; set; } = DateTime.UtcNow;
    public DateTime EndUtc { get; set; }
}

public class SmsRequest : TenantEntity
{
    public string ToNumber { get; set; } = "";
    public string Body { get; set; } = "";
    public SmsStatus Status { get; set; } = SmsStatus.Requested;
    public string? ProviderMessageId { get; set; }
}

public class Notification : TenantEntity
{
    public Guid? UserId { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public string Kind { get; set; } = "info";
    public bool IsRead { get; set; }
    public string? DedupeKey { get; set; }
}

/// <summary>A phone or browser that asked for push notifications. One row per device; the whole Web Push state lives here.</summary>
public class PushSubscription : TenantEntity
{
    public Guid UserId { get; set; }
    public string Endpoint { get; set; } = "";
    public string EndpointHash { get; set; } = "";
    public string P256dh { get; set; } = "";
    public string Auth { get; set; } = "";
    /// <summary>Comma separated groups the farmer switched off: spray, expense, due, weather, scheme, price.</summary>
    public string MutedGroups { get; set; } = "";
    /// <summary>Notifications created after this moment are still to be sent to this device.</summary>
    public DateTime SentUpToUtc { get; set; }
}
