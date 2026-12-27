namespace KrushiMitra.Domain.Common;

public enum LandOwnership { Owned = 1, Rented = 2, Leased = 3 }
public enum ActivityType { LandPreparation = 1, Ploughing, Sowing, Plantation, Spraying, Fertilization, Irrigation, Pruning, Weeding, Harvesting, Labour, EquipmentUsage, Transportation, Other }
public enum PaymentMode { Cash = 1, Upi, Bank, Cheque, Credit }
public enum TransactionType { Expense = 1, Income = 2 }
public enum TransactionSource { Manual = 1, Spray, Fertilizer, Irrigation, Labour, Purchase, Harvest, Sale, Loan, Insurance }
public enum ExpenseCategory { Seeds = 1, Plants, AgriProducts, Fertilizers, Labour, Irrigation, Electricity, Diesel, Machinery, EquipmentMaintenance, LandRent, Transportation, Packaging, Harvesting, LoanInterest, Commission, Storage, Other }
public enum FertilizerKind { Organic = 1, Chemical, WaterSoluble, Micronutrient, Compost, Manure, Fertigation, Foliar }
public enum IrrigationMethod { Drip = 1, Sprinkler, Flood, Other }
public enum WaterSourceKind { Borewell = 1, Well, FarmPond, Canal, River, Tanker }
public enum WageType { Daily = 1, Hourly, PieceRate, Monthly }
public enum InventoryCategory { AgriProduct = 1, Fertilizer, Seed, Equipment, SparePart, Packaging, Other }
public enum StockMovementType { Inward = 1, Outward, Adjustment, TransferIn, TransferOut, PurchaseReturn, Consumption }
public enum SaleChannel { Direct = 1, Trader, MarketCommittee, Wholesale, Retail }
public enum LoanKind { Agricultural = 1, Bank, Private, SupplierCredit }
public enum OrderStatus { Pending = 1, Confirmed, Dispatched, Delivered, Cancelled, Disputed }
public enum SmsStatus { Requested = 1, ComposerOpened, UserReportedSent, ProviderQueued, ProviderDelivered, Failed }
public enum SubscriptionStatus { Trial = 1, Active, GracePeriod, Expired, Cancelled }
public enum TenantKind { Farmer = 1, Shop, Trader, Expert, EquipmentProvider, Admin, Vet, Dairy }
public enum MilkType { Cow = 1, Buffalo }
public enum MilkShift { Morning = 1, Evening }
public enum DairyAdjustKind { Advance = 1, Feed, Deduction, Bonus }
public enum DairyRequestKind { Advance = 1, Feed, Complaint, Other }
public enum DairyRequestStatus { Pending = 1, Accepted, Rejected }
public enum DairyExpenseKind { Electricity = 1, Transport, Salary, Other }
public enum DairySaleKind { Union = 1, Product, Other }
public enum LabKind { Soil = 1, Water }
public enum Species { Cow = 1, Buffalo, Goat, Sheep, Other }
public enum VetKind { Vaccination = 1, Visit, Breeding, Treatment, Feeding }
public enum TicketKind { Support = 1, Feedback, Bug, FeatureRequest }
public enum TicketStatus { Open = 1, InProgress, Resolved, Closed }
public enum ListingStatus { Active = 1, Sold, Closed }
public enum OfferStatus { Pending = 1, Accepted, Rejected, Withdrawn }
public enum EquipmentKind { Tractor = 1, Rotavator, Cultivator, Harvester, Sprayer, Drone, WaterTanker, Transport, Other }
public enum BookingStatus { Requested = 1, Confirmed, Rejected, Cancelled, Completed }
public enum ConsultStatus { Open = 1, Answered, Closed }
public enum DocCategory { Land = 1, SevenTwelve, Bill, PurchaseInvoice, SalesInvoice, Loan, Insurance, SoilReport, WaterReport, FarmPhoto, Other }
public enum PaymentStatus { Created = 1, Paid, Failed, Refunded }
