namespace KrushiMitra.Domain.Common;

public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    /// <summary>Optimistic concurrency token, refreshed on every save.</summary>
    public Guid RowVersion { get; set; } = Guid.NewGuid();
}

/// <summary>Entity owned by a tenant (one farmer account / business). Filtered globally by TenantId.</summary>
public abstract class TenantEntity : BaseEntity
{
    public Guid TenantId { get; set; }
}
