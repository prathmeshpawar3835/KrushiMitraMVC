using KrushiMitra.Domain.Common;

namespace KrushiMitra.Domain.Entities;

// ---- Soil & water ----
public class LabTest : TenantEntity
{
    public LabKind Kind { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public Guid? PlotId { get; set; }
    public string? Laboratory { get; set; }
    public decimal Ph { get; set; }
    public decimal Ec { get; set; }
    public decimal OrganicCarbon { get; set; }
    public decimal Nitrogen { get; set; }
    public decimal Phosphorus { get; set; }
    public decimal Potassium { get; set; }
    public string? Micronutrients { get; set; }
    public string? Observations { get; set; }
    public DateTime? NextTestDate { get; set; }
}

// ---- Livestock ----
public class Animal : TenantEntity { public string TagNo { get; set; } = ""; public string? Name { get; set; } public Species Species { get; set; } public string? Breed { get; set; } public DateTime? BirthDate { get; set; } public bool IsActive { get; set; } = true; }
public class MilkRecord : TenantEntity { public Guid AnimalId { get; set; } public DateTime Date { get; set; } = DateTime.Today; public decimal Litres { get; set; } public decimal FatPercent { get; set; } public decimal SoldLitres { get; set; } public decimal RatePerLitre { get; set; } }
public class VetRecord : TenantEntity { public Guid AnimalId { get; set; } public VetKind Kind { get; set; } public DateTime Date { get; set; } = DateTime.Today; public string? Description { get; set; } public decimal Cost { get; set; } public DateTime? NextDue { get; set; } }

// ---- Info / support ----
public class GovScheme : BaseEntity
{
    public string Name { get; set; } = ""; public string? Department { get; set; } public string? Description { get; set; } public string? Eligibility { get; set; }
    public string? DocumentsRequired { get; set; } public DateTime? Deadline { get; set; } public string OfficialUrl { get; set; } = ""; public string? District { get; set; }
    public DateTime LastUpdated { get; set; } = DateTime.Today; public bool IsActive { get; set; } = true;
}
public class SavedScheme : TenantEntity { public Guid SchemeId { get; set; } }
public class SupportTicket : TenantEntity { public TicketKind Kind { get; set; } public string Subject { get; set; } = ""; public string Message { get; set; } = ""; public TicketStatus Status { get; set; } = TicketStatus.Open; public string? Reply { get; set; } }

// ---- Marketplace: produce ----
public class ProduceListing : TenantEntity
{
    public string Crop { get; set; } = ""; public string? Variety { get; set; } public decimal QuantityKg { get; set; } public string? Grade { get; set; }
    public decimal ExpectedPricePerKg { get; set; } public DateTime? HarvestDate { get; set; } public string? Village { get; set; } public string? District { get; set; }
    public string? Delivery { get; set; } public string? Description { get; set; } public ListingStatus Status { get; set; } = ListingStatus.Active; public string SellerName { get; set; } = "";
}
public class Offer : TenantEntity { public Guid ListingId { get; set; } public Guid SellerTenantId { get; set; } public decimal PricePerKg { get; set; } public decimal QuantityKg { get; set; } public string? Message { get; set; } public OfferStatus Status { get; set; } = OfferStatus.Pending; public string BuyerName { get; set; } = ""; }
public class MarketOrder : TenantEntity { public Guid ListingId { get; set; } public Guid SellerTenantId { get; set; } public Guid? OfferId { get; set; } public decimal QuantityKg { get; set; } public decimal PricePerKg { get; set; } public OrderStatus Status { get; set; } = OrderStatus.Pending; public decimal PaidAmount { get; set; } public string? DisputeNote { get; set; } public string Crop { get; set; } = ""; public string BuyerName { get; set; } = ""; public string SellerName { get; set; } = ""; public decimal Total => QuantityKg * PricePerKg; }
public class Review : TenantEntity { public Guid TargetTenantId { get; set; } public string TargetKind { get; set; } = ""; public int Rating { get; set; } public string? Comment { get; set; } public string AuthorName { get; set; } = ""; }

// ---- Marketplace: shops ----
public class ShopProfile : TenantEntity { public string Name { get; set; } = ""; public string? Village { get; set; } public string? Taluka { get; set; } public string? District { get; set; } public string? Phone { get; set; } public string? LicenseNo { get; set; } public bool IsVerified { get; set; } public bool Delivery { get; set; } public bool Pickup { get; set; } = true; }
public class ShopProduct : TenantEntity
{
    public string Name { get; set; } = ""; public string? Manufacturer { get; set; } public string? ActiveIngredient { get; set; } public string? Category { get; set; } public string? Formulation { get; set; }
    public decimal PackSize { get; set; } public string PackUnit { get; set; } = "ml"; public decimal Mrp { get; set; } public decimal Price { get; set; } public decimal DeliveryCharge { get; set; }
    public bool InStock { get; set; } = true; public bool IsRegulated { get; set; } public DateTime PriceUpdatedUtc { get; set; } = DateTime.UtcNow;
}
public class PriceHistory : TenantEntity { public Guid ShopProductId { get; set; } public decimal Price { get; set; } }
public class ShopOrder : TenantEntity { public Guid ProductId { get; set; } public Guid ShopTenantId { get; set; } public string ProductName { get; set; } = ""; public string ShopName { get; set; } = ""; public string BuyerName { get; set; } = ""; public decimal Quantity { get; set; } public decimal UnitPrice { get; set; } public bool Delivery { get; set; } public OrderStatus Status { get; set; } = OrderStatus.Pending; public decimal PaidAmount { get; set; } }

// ---- Equipment ----
public class EquipmentListing : TenantEntity { public EquipmentKind Kind { get; set; } public string Title { get; set; } = ""; public string? ServiceArea { get; set; } public decimal RatePerHour { get; set; } public decimal RatePerDay { get; set; } public bool IsActive { get; set; } = true; public string? Description { get; set; } public string ProviderName { get; set; } = ""; public bool IsRegulated { get; set; } }
public class EquipBooking : TenantEntity { public Guid ListingId { get; set; } public Guid ProviderTenantId { get; set; } public string Title { get; set; } = ""; public DateTime Start { get; set; } public DateTime End { get; set; } public decimal Amount { get; set; } public BookingStatus Status { get; set; } = BookingStatus.Requested; public string? Address { get; set; } public string RequesterName { get; set; } = ""; }

// ---- Experts ----
public class ExpertProfile : TenantEntity { public string Name { get; set; } = ""; public string? Qualification { get; set; } public string? Specialization { get; set; } public string? District { get; set; } public decimal FeeInr { get; set; } public bool IsVerified { get; set; } public string? Bio { get; set; } }
public class Consultation : TenantEntity { public Guid ExpertProfileId { get; set; } public Guid ExpertTenantId { get; set; } public string Subject { get; set; } = ""; public ConsultStatus Status { get; set; } = ConsultStatus.Open; public bool ShareFarmReport { get; set; } public decimal Fee { get; set; } public string FarmerName { get; set; } = ""; public string ExpertName { get; set; } = ""; }
public class ConsultationMessage : TenantEntity { public Guid ConsultationId { get; set; } public string AuthorName { get; set; } = ""; public bool FromExpert { get; set; } public string Body { get; set; } = ""; }

// ---- Community ----
public class CommunityPost : TenantEntity { public string AuthorName { get; set; } = ""; public string Group { get; set; } = "General"; public string Title { get; set; } = ""; public string Body { get; set; } = ""; public bool IsHidden { get; set; } public int ReportCount { get; set; } public bool ByExpert { get; set; } }
public class CommunityComment : TenantEntity { public Guid PostId { get; set; } public string AuthorName { get; set; } = ""; public string Body { get; set; } = ""; public bool ByExpert { get; set; } }
public class ContentReport : TenantEntity { public Guid PostId { get; set; } public string Reason { get; set; } = ""; }
public class UserBlock : TenantEntity { public Guid BlockedTenantId { get; set; } }

// ---- Platform ----
public class AppSetting : BaseEntity { public string Key { get; set; } = ""; public string Value { get; set; } = ""; }
public class AiUsage : TenantEntity { public string Month { get; set; } = ""; public int Requests { get; set; } public int Tokens { get; set; } }
public class AiConversation : TenantEntity { public Guid UserId { get; set; } public string Question { get; set; } = ""; public string Answer { get; set; } = ""; public string Source { get; set; } = "deterministic"; }
public class TargetAlert : TenantEntity { public string Commodity { get; set; } = ""; public decimal TargetPrice { get; set; } public bool Above { get; set; } = true; public bool Triggered { get; set; } }
public class Coupon : BaseEntity { public string Code { get; set; } = ""; public int Percent { get; set; } public DateTime ValidTill { get; set; } public int MaxUses { get; set; } = 100; public int Used { get; set; } public bool IsActive { get; set; } = true; }
public class PaymentRecord : BaseEntity { public Guid TenantId { get; set; } public Guid PlanId { get; set; } public decimal Amount { get; set; } public PaymentStatus Status { get; set; } = PaymentStatus.Created; public string? RazorpayOrderId { get; set; } public string? RazorpayPaymentId { get; set; } public string? CouponCode { get; set; } public string Mode { get; set; } = "sandbox"; }
public class DocumentFile : TenantEntity { public string FileName { get; set; } = ""; public string StoredName { get; set; } = ""; public string ContentType { get; set; } = ""; public long SizeBytes { get; set; } public DocCategory Category { get; set; } public string? Note { get; set; } }

// ---- Udhari vahi (party ledger). Kept separate from the farm finance ledger so nothing is counted twice. ----
public enum PartyKind { Customer = 1, Supplier, Worker, Other, Doctor }
public class KhataParty : TenantEntity { public string Name { get; set; } = ""; public string? Phone { get; set; } public PartyKind Kind { get; set; } = PartyKind.Customer; public string? Village { get; set; } public DateTime? DueDate { get; set; } }
/// <summary>Gave = I gave money/goods on credit (party owes me more). Not Gave = I received (party owes me less).</summary>
public class KhataEntry : TenantEntity { public Guid PartyId { get; set; } public bool Gave { get; set; } public decimal Amount { get; set; } public DateTime Date { get; set; } public string? Note { get; set; } public string? ClientRequestId { get; set; } }

// ---- Veterinary doctors ----
/// <summary>A vet's public card. Farmers see it only after an admin approves it and only inside the same taluka or village.</summary>
public class VetProfile : TenantEntity
{
    public string Name { get; set; } = ""; public string Phone { get; set; } = ""; public string Qualification { get; set; } = ""; public string RegistrationNumber { get; set; } = "";
    public string? ClinicName { get; set; } public string? Address { get; set; } public string Village { get; set; } = ""; public string Taluka { get; set; } = ""; public string District { get; set; } = "";
    public string? Services { get; set; } public string? Timings { get; set; } public decimal VisitFee { get; set; } public bool HomeVisit { get; set; }
    /// <summary>The vet agreed to show the phone number to farmers.</summary>
    public bool IsListed { get; set; } public bool IsVerified { get; set; }
}

/// <summary>A medicine the vet keeps. Stock goes up with purchases and down with bills.</summary>
public class VetMedicine : TenantEntity { public string Name { get; set; } = ""; public string Form { get; set; } = "Other"; public decimal Stock { get; set; } public decimal SellRate { get; set; } }
public class VetPurchase : TenantEntity { public DateTime Date { get; set; } public Guid MedicineId { get; set; } public string MedicineName { get; set; } = ""; public string Supplier { get; set; } = ""; public decimal Quantity { get; set; } public decimal Rate { get; set; } public decimal Total { get; set; } public decimal Paid { get; set; } }
/// <summary>One treatment and its bill, written by the vet.</summary>
public class VetCase : TenantEntity
{
    public DateTime Date { get; set; } public string FarmerName { get; set; } = ""; public string? FarmerPhone { get; set; } public string? Village { get; set; }
    public Species Animal { get; set; } = Species.Cow; public string? AnimalTag { get; set; } public string Disease { get; set; } = ""; public string? Treatment { get; set; }
    public decimal VisitFee { get; set; } public decimal MedicineTotal { get; set; } public decimal Total { get; set; } public decimal Paid { get; set; }
}
public class VetCaseMedicine : TenantEntity { public Guid CaseId { get; set; } public Guid MedicineId { get; set; } public string Name { get; set; } = ""; public decimal Quantity { get; set; } public decimal Rate { get; set; } public decimal Amount { get; set; } }
public enum VisitStatus { Requested = 1, Accepted, Rejected, Done, Cancelled }
/// <summary>A farmer asks a vet to come. Belongs to the farmer; the vet reaches it through VetTenantId.</summary>
public class VetVisit : TenantEntity
{
    public Guid VetTenantId { get; set; } public string VetName { get; set; } = ""; public string FarmerName { get; set; } = ""; public string FarmerPhone { get; set; } = ""; public string? Village { get; set; }
    public Species Animal { get; set; } = Species.Cow; public string Problem { get; set; } = ""; public DateTime PreferredDate { get; set; } public VisitStatus Status { get; set; } = VisitStatus.Requested; public string? Reply { get; set; }
}

/// <summary>A next check-up or vaccination date set by the vet. FarmerTenantId is filled only when that farmer has asked this vet for a visit.</summary>
public class VetFollowUp : TenantEntity
{
    public Guid? CaseId { get; set; } public Guid? FarmerTenantId { get; set; } public DateTime Date { get; set; } public string FarmerName { get; set; } = ""; public string? FarmerPhone { get; set; } public string? Village { get; set; }
    public Species Animal { get; set; } = Species.Cow; public string? AnimalTag { get; set; } public string Purpose { get; set; } = ""; public bool Done { get; set; }
}
public enum VetPaymentStatus { Waiting = 1, Received, NotReceived }
/// <summary>Money a farmer says they gave a vet. Belongs to the farmer; it counts only after the vet confirms it.</summary>
public class VetPayment : TenantEntity
{
    public Guid VetTenantId { get; set; } public string FarmerName { get; set; } = ""; public string? FarmerPhone { get; set; }
    public decimal Amount { get; set; } public DateTime Date { get; set; } public string Mode { get; set; } = "Cash"; public string? Note { get; set; }
    public VetPaymentStatus Status { get; set; } = VetPaymentStatus.Waiting;
}
/// <summary>Every change to a medicine's stock and why it happened.</summary>
public class VetStockLog : TenantEntity { public Guid MedicineId { get; set; } public string MedicineName { get; set; } = ""; public DateTime Date { get; set; } public decimal Change { get; set; } public decimal StockAfter { get; set; } public string Reason { get; set; } = ""; public string? Note { get; set; } }
public enum InseminationOutcome { Waiting = 1, Pregnant, NotPregnant, Calved }
/// <summary>Artificial insemination and the pregnancy that may follow.</summary>
public class VetInsemination : TenantEntity
{
    public Guid? FarmerTenantId { get; set; } public DateTime Date { get; set; } public string FarmerName { get; set; } = ""; public string? FarmerPhone { get; set; } public string? Village { get; set; }
    public Species Animal { get; set; } = Species.Cow; public string? AnimalTag { get; set; } public string? SemenNo { get; set; }
    public DateTime CheckDate { get; set; } public DateTime ExpectedCalving { get; set; } public InseminationOutcome Result { get; set; } = InseminationOutcome.Waiting;
}
public class VetStockAlert : TenantEntity { public Guid MedicineId { get; set; } public decimal MinStock { get; set; } }
public class VetExpiry : TenantEntity { public Guid PurchaseId { get; set; } public Guid MedicineId { get; set; } public string MedicineName { get; set; } = ""; public DateTime ExpiryDate { get; set; } public bool Cleared { get; set; } }
/// <summary>Photo of a sick animal sent with a visit request. Belongs to the farmer.</summary>
public class VetVisitPhoto : TenantEntity { public Guid VisitId { get; set; } public string ContentType { get; set; } = ""; public byte[] Data { get; set; } = Array.Empty<byte>(); }
/// <summary>Records that a vet's bill came from this farmer's visit request. Belongs to the farmer.</summary>
public class VetBillLink : TenantEntity { public Guid CaseId { get; set; } public Guid VetTenantId { get; set; } }

// ---- Shop counter and trade chat ----
/// <summary>A bill made at the shop counter. Lines are kept as written, so a later price change does not alter an old bill.</summary>
public class ShopBill : TenantEntity { public string Number { get; set; } = ""; public string? CustomerName { get; set; } public string? CustomerPhone { get; set; } public string Lines { get; set; } = ""; public decimal Total { get; set; } }
public class ShopStock : TenantEntity { public Guid ShopProductId { get; set; } public decimal Quantity { get; set; } }
/// <summary>One message about an offer. Only the buyer and the seller of that offer may read it, which the controller checks.</summary>
public class TradeMessage : BaseEntity { public Guid OfferId { get; set; } public Guid FromTenantId { get; set; } public string FromName { get; set; } = ""; public string Text { get; set; } = ""; }
