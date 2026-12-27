using System.Linq.Expressions;
using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Persistence;

public class AppDbContext : IdentityDbContext<AppUser, AppRole, Guid>, IAppDbContext
{
    private readonly ICurrentUser _current;
    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser current) : base(options) => _current = current;

    // Evaluated per query by EF (property on context instance) => strict tenant isolation.
    public Guid CurrentTenantId => _current.TenantId;
    public bool BypassTenant => _current.IsSuperAdmin;

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Farm> Farms => Set<Farm>();
    public DbSet<Plot> Plots => Set<Plot>();
    public DbSet<CropMaster> CropMasters => Set<CropMaster>();
    public DbSet<Crop> Crops => Set<Crop>();
    public DbSet<DiaryEntry> DiaryEntries => Set<DiaryEntry>();
    public DbSet<SprayRecord> SprayRecords => Set<SprayRecord>();
    public DbSet<SprayItem> SprayItems => Set<SprayItem>();
    public DbSet<FertilizerRecord> FertilizerRecords => Set<FertilizerRecord>();
    public DbSet<FertilizerItem> FertilizerItems => Set<FertilizerItem>();
    public DbSet<IrrigationRecord> IrrigationRecords => Set<IrrigationRecord>();
    public DbSet<Worker> Workers => Set<Worker>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<FinanceTransaction> FinanceTransactions => Set<FinanceTransaction>();
    public DbSet<HarvestRecord> HarvestRecords => Set<HarvestRecord>();
    public DbSet<SaleRecord> SaleRecords => Set<SaleRecord>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<InsurancePolicy> InsurancePolicies => Set<InsurancePolicy>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<TenantSubscription> TenantSubscriptions => Set<TenantSubscription>();
    public DbSet<SmsRequest> SmsRequests => Set<SmsRequest>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();
    public DbSet<VetProfile> VetProfiles => Set<VetProfile>();
    public DbSet<VetMedicine> VetMedicines => Set<VetMedicine>();
    public DbSet<VetPurchase> VetPurchases => Set<VetPurchase>();
    public DbSet<VetCase> VetCases => Set<VetCase>();
    public DbSet<VetCaseMedicine> VetCaseMedicines => Set<VetCaseMedicine>();
    public DbSet<VetVisit> VetVisits => Set<VetVisit>();
    public DbSet<VetBillLink> VetBillLinks => Set<VetBillLink>();
    public DbSet<VetPayment> VetPayments => Set<VetPayment>();
    public DbSet<VetStockLog> VetStockLogs => Set<VetStockLog>();
    public DbSet<VetFollowUp> VetFollowUps => Set<VetFollowUp>();
    public DbSet<VetInsemination> VetInseminations => Set<VetInsemination>();
    public DbSet<VetStockAlert> VetStockAlerts => Set<VetStockAlert>();
    public DbSet<VetExpiry> VetExpiries => Set<VetExpiry>();
    public DbSet<VetVisitPhoto> VetVisitPhotos => Set<VetVisitPhoto>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<LoginHistory> LoginHistories => Set<LoginHistory>();
    public DbSet<LabTest> LabTests => Set<LabTest>();
    public DbSet<Animal> Animals => Set<Animal>();
    public DbSet<MilkRecord> MilkRecords => Set<MilkRecord>();
    public DbSet<VetRecord> VetRecords => Set<VetRecord>();
    public DbSet<GovScheme> GovSchemes => Set<GovScheme>();
    public DbSet<SavedScheme> SavedSchemes => Set<SavedScheme>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<ProduceListing> ProduceListings => Set<ProduceListing>();
    public DbSet<Offer> Offers => Set<Offer>();
    public DbSet<MarketOrder> MarketOrders => Set<MarketOrder>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ShopProfile> ShopProfiles => Set<ShopProfile>();
    public DbSet<ShopProduct> ShopProducts => Set<ShopProduct>();
    public DbSet<PriceHistory> PriceHistories => Set<PriceHistory>();
    public DbSet<ShopOrder> ShopOrders => Set<ShopOrder>();
    public DbSet<EquipmentListing> EquipmentListings => Set<EquipmentListing>();
    public DbSet<EquipBooking> EquipBookings => Set<EquipBooking>();
    public DbSet<ExpertProfile> ExpertProfiles => Set<ExpertProfile>();
    public DbSet<Consultation> Consultations => Set<Consultation>();
    public DbSet<ConsultationMessage> ConsultationMessages => Set<ConsultationMessage>();
    public DbSet<CommunityPost> CommunityPosts => Set<CommunityPost>();
    public DbSet<CommunityComment> CommunityComments => Set<CommunityComment>();
    public DbSet<ContentReport> ContentReports => Set<ContentReport>();
    public DbSet<UserBlock> UserBlocks => Set<UserBlock>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();
    public DbSet<AiUsage> AiUsages => Set<AiUsage>();
    public DbSet<AiConversation> AiConversations => Set<AiConversation>();
    public DbSet<TargetAlert> TargetAlerts => Set<TargetAlert>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<PaymentRecord> PaymentRecords => Set<PaymentRecord>();
    public DbSet<DocumentFile> DocumentFiles => Set<DocumentFile>();
    public DbSet<KhataParty> KhataParties => Set<KhataParty>();
    public DbSet<KhataEntry> KhataEntries => Set<KhataEntry>();

    public DbSet<DairyProfile> DairyProfiles => Set<DairyProfile>();
    public DbSet<DairyMember> DairyMembers => Set<DairyMember>();
    public DbSet<DairyRate> DairyRates => Set<DairyRate>();
    public DbSet<DairyCollection> DairyCollections => Set<DairyCollection>();
    public DbSet<DairyAdjustment> DairyAdjustments => Set<DairyAdjustment>();
    public DbSet<DairyPayment> DairyPayments => Set<DairyPayment>();
    public DbSet<DairyRequest> DairyRequests => Set<DairyRequest>();
    public DbSet<DairyExpense> DairyExpenses => Set<DairyExpense>();
    public DbSet<ShopBill> ShopBills => Set<ShopBill>();
    public DbSet<ShopStock> ShopStocks => Set<ShopStock>();
    public DbSet<TradeMessage> TradeMessages => Set<TradeMessage>();
    public DbSet<DairyCustomer> DairyCustomers => Set<DairyCustomer>();
    public DbSet<DairyDelivery> DairyDeliveries => Set<DairyDelivery>();
    public DbSet<DairySale> DairySales => Set<DairySale>();
    public DbSet<DairyStock> DairyStocks => Set<DairyStock>();
    public DbSet<DairyStockMove> DairyStockMoves => Set<DairyStockMove>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<KhataEntry>().HasIndex(e => new { e.TenantId, e.PartyId });
        b.Entity<KhataEntry>().HasIndex(e => new { e.TenantId, e.ClientRequestId }).IsUnique();

        foreach (var et in b.Model.GetEntityTypes().ToList())
        {
            var t = et.ClrType;
            if (!typeof(BaseEntity).IsAssignableFrom(t)) continue;
            b.Entity(t).Property(nameof(BaseEntity.RowVersion)).IsConcurrencyToken();

            foreach (var p in t.GetProperties().Where(p => p.PropertyType == typeof(decimal) || p.PropertyType == typeof(decimal?)))
                b.Entity(t).Property(p.Name).HasPrecision(18, 2);

            var param = Expression.Parameter(t, "e");
            Expression body = Expression.Equal(Expression.Property(param, nameof(BaseEntity.IsDeleted)), Expression.Constant(false));
            if (typeof(TenantEntity).IsAssignableFrom(t))
            {
                var ctx = Expression.Constant(this);
                var tenantMatch = Expression.Equal(Expression.Property(param, nameof(TenantEntity.TenantId)), Expression.Property(ctx, nameof(CurrentTenantId)));
                var bypass = Expression.Property(ctx, nameof(BypassTenant));
                body = Expression.AndAlso(body, Expression.OrElse(bypass, tenantMatch));
            }
            b.Entity(t).HasQueryFilter(Expression.Lambda(body, param));
            if (typeof(TenantEntity).IsAssignableFrom(t)) b.Entity(t).HasIndex(nameof(TenantEntity.TenantId));
        }

        b.Entity<Farm>().HasMany(f => f.Plots).WithOne(p => p.Farm).HasForeignKey(p => p.FarmId);
        b.Entity<Crop>().HasOne(c => c.CropMaster).WithMany().HasForeignKey(c => c.CropMasterId);
        b.Entity<SprayRecord>().HasMany(s => s.Items).WithOne().HasForeignKey(i => i.SprayRecordId);
        b.Entity<SprayRecord>().HasIndex(s => new { s.TenantId, s.ClientRequestId }).IsUnique().HasFilter("\"ClientRequestId\" IS NOT NULL");
        b.Entity<DiaryEntry>().HasIndex(s => new { s.TenantId, s.ClientRequestId }).IsUnique().HasFilter("\"ClientRequestId\" IS NOT NULL");
        b.Entity<FinanceTransaction>().HasIndex(t => new { t.TenantId, t.Source, t.SourceId });
        b.Entity<FinanceTransaction>().HasIndex(t => new { t.TenantId, t.Date });
        b.Entity<FinanceTransaction>().Ignore(t => t.Outstanding);
        b.Entity<HarvestRecord>().Ignore(h => h.NetKg);
        b.Entity<SaleRecord>().Ignore(s => s.Gross).Ignore(s => s.NetAmount);
        b.Entity<SubscriptionPlan>().HasIndex(p => p.Code).IsUnique();
        b.Entity<MarketOrder>().Ignore(o => o.Total);
        b.Entity<Coupon>().HasIndex(c => c.Code).IsUnique();
        b.Entity<PaymentRecord>().HasIndex(p => p.RazorpayPaymentId).IsUnique().HasFilter("\"RazorpayPaymentId\" IS NOT NULL");
        b.Entity<AppSetting>().HasIndex(s => s.Key).IsUnique();
        b.Entity<Notification>().HasIndex(n => new { n.TenantId, n.DedupeKey });
        b.Entity<VetVisit>().HasIndex(v => new { v.VetTenantId, v.Status });
        b.Entity<VetCaseMedicine>().HasIndex(m => m.CaseId);
        b.Entity<VetFollowUp>().HasIndex(x => x.FarmerTenantId);
        b.Entity<VetInsemination>().HasIndex(x => x.FarmerTenantId);
        b.Entity<VetVisitPhoto>().HasIndex(x => x.VisitId);
        b.Entity<VetStockLog>().HasIndex(x => new { x.TenantId, x.MedicineId });
        b.Entity<VetPayment>().HasIndex(x => new { x.VetTenantId, x.Status });
        // one live row per key; removed (soft-deleted) rows do not block a new one
        const string live = "\"IsDeleted\" = 0";
        b.Entity<DairyMember>().HasIndex(m => new { m.TenantId, m.Code }).IsUnique().HasFilter(live);
        b.Entity<DairyMember>().HasIndex(m => m.Phone);
        b.Entity<DairyMember>().HasIndex(m => m.LinkedTenantId);
        b.Entity<DairyCollection>().HasIndex(c => new { c.TenantId, c.MemberId, c.Date, c.Shift, c.MilkType }).IsUnique().HasFilter(live);
        b.Entity<DairyCollection>().HasIndex(c => new { c.TenantId, c.Date });
        b.Entity<DairyDelivery>().HasIndex(x => new { x.TenantId, x.CustomerId, x.Date }).IsUnique().HasFilter(live);
        b.Entity<DairyAdjustment>().HasIndex(x => new { x.TenantId, x.MemberId });
        b.Entity<DairyPayment>().HasIndex(x => new { x.TenantId, x.MemberId });
        b.Entity<DairyRequest>().HasIndex(x => new { x.TenantId, x.Status });
        foreach (var t in new[] { typeof(DairyRate), typeof(DairyCollection) })
            foreach (var p in t.GetProperties().Where(p => p.Name.Contains("Fat") || p.Name.Contains("Snf"))) b.Entity(t).Property(p.Name).HasPrecision(5, 2);
        b.Entity<PushSubscription>().HasIndex(p => p.EndpointHash).IsUnique();
        b.Entity<PushSubscription>().Property(p => p.EndpointHash).HasMaxLength(64);
        b.Entity<ProduceListing>().HasIndex(l => new { l.Status, l.Crop });
        b.Entity<ShopProduct>().HasIndex(p => p.Name);
        b.Entity<EquipBooking>().HasIndex(x => new { x.ListingId, x.Start });
        b.Entity<RolePermission>().HasIndex(p => new { p.RoleId, p.Module, p.Action }).IsUnique();
        b.Entity<AppUser>().HasIndex(u => u.TenantId);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var user = _current.UserId?.ToString();
        foreach (var e in ChangeTracker.Entries<BaseEntity>().ToList())
        {
            switch (e.State)
            {
                case EntityState.Added:
                    e.Entity.CreatedAtUtc = now; e.Entity.CreatedBy = user;
                    if (e.Entity is TenantEntity te && te.TenantId == Guid.Empty) te.TenantId = _current.TenantId;
                    break;
                case EntityState.Modified:
                    e.Entity.UpdatedAtUtc = now; e.Entity.UpdatedBy = user; e.Entity.RowVersion = Guid.NewGuid();
                    break;
                case EntityState.Deleted: // soft delete
                    e.State = EntityState.Modified;
                    e.Entity.IsDeleted = true; e.Entity.DeletedAtUtc = now; e.Entity.UpdatedBy = user; e.Entity.RowVersion = Guid.NewGuid();
                    break;
            }
            if (e.Entity is not AuditLog && e.State is EntityState.Added or EntityState.Modified)
                AuditLogs.Add(new AuditLog { TenantId = (e.Entity as TenantEntity)?.TenantId, UserId = user, EntityName = e.Entity.GetType().Name, EntityId = e.Entity.Id.ToString(), Action = e.State.ToString() });
        }
        return await base.SaveChangesAsync(ct);
    }
}
