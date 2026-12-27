using KrushiMitra.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Application.Abstractions;

public interface ICurrentUser
{
    Guid? UserId { get; }
    Guid TenantId { get; }
    bool IsAuthenticated { get; }
    bool IsSuperAdmin { get; }
    bool HasPermission(string module, string action);
}

public interface IAppDbContext
{
    DbSet<Tenant> Tenants { get; }
    DbSet<Farm> Farms { get; }
    DbSet<Plot> Plots { get; }
    DbSet<CropMaster> CropMasters { get; }
    DbSet<Crop> Crops { get; }
    DbSet<DiaryEntry> DiaryEntries { get; }
    DbSet<SprayRecord> SprayRecords { get; }
    DbSet<SprayItem> SprayItems { get; }
    DbSet<FertilizerRecord> FertilizerRecords { get; }
    DbSet<FertilizerItem> FertilizerItems { get; }
    DbSet<IrrigationRecord> IrrigationRecords { get; }
    DbSet<Worker> Workers { get; }
    DbSet<Attendance> Attendances { get; }
    DbSet<Supplier> Suppliers { get; }
    DbSet<InventoryItem> InventoryItems { get; }
    DbSet<StockMovement> StockMovements { get; }
    DbSet<FinanceTransaction> FinanceTransactions { get; }
    DbSet<HarvestRecord> HarvestRecords { get; }
    DbSet<SaleRecord> SaleRecords { get; }
    DbSet<Loan> Loans { get; }
    DbSet<InsurancePolicy> InsurancePolicies { get; }
    DbSet<SubscriptionPlan> SubscriptionPlans { get; }
    DbSet<TenantSubscription> TenantSubscriptions { get; }
    DbSet<SmsRequest> SmsRequests { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<AuditLog> AuditLogs { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
