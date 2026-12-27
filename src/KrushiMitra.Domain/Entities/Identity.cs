using KrushiMitra.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace KrushiMitra.Domain.Entities;

public class AppUser : IdentityUser<Guid>
{
    public Guid TenantId { get; set; }
    public string FullName { get; set; } = "";
    public string Language { get; set; } = "mr";
    public string? Village { get; set; }
    public string? Taluka { get; set; }
    public string? District { get; set; }
    public string State { get; set; } = "Maharashtra";
    public string? ProfilePhotoPath { get; set; }
    public bool PrivacyConsent { get; set; }
    public DateTime? ConsentAtUtc { get; set; }
    public bool OnboardingComplete { get; set; }
    public bool SmsOptIn { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class AppRole : IdentityRole<Guid>
{
    public bool IsSystem { get; set; }
    public string? DisplayMr { get; set; }
    public string? DisplayHi { get; set; }
    public string? DisplayEn { get; set; }
}

/// <summary>Grants a role one action on one module (e.g. Spray.Add). Checked server-side on every request.</summary>
public class RolePermission : BaseEntity
{
    public Guid RoleId { get; set; }
    public string Module { get; set; } = "";
    public string Action { get; set; } = "";
}

public class Tenant : BaseEntity
{
    public string Name { get; set; } = "";
    public TenantKind Kind { get; set; } = TenantKind.Farmer;
    public bool IsDemo { get; set; }
    public bool IsActive { get; set; } = true;
}

public class LoginHistory : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public bool Success { get; set; }
}

public class AuditLog : BaseEntity
{
    public Guid? TenantId { get; set; }
    public string? UserId { get; set; }
    public string EntityName { get; set; } = "";
    public string EntityId { get; set; } = "";
    public string Action { get; set; } = "";
    public string? Changes { get; set; }
}
