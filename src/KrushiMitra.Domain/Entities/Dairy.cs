using KrushiMitra.Domain.Common;

namespace KrushiMitra.Domain.Entities;

// Every dairy row belongs to the dairy's own tenant, so one dairy can never read another's books.
// A farmer sees their own rows across dairies only through DairyFarmerService (matched by mobile number).

public class DairyProfile : TenantEntity
{
    public string Name { get; set; } = "";
    public string? Phone { get; set; }
    public string? Village { get; set; }
    public string? UpiId { get; set; }
    /// <summary>Days in one payment cycle.</summary>
    public int CycleDays { get; set; } = 10;
    /// <summary>Entries dated on or before this day are closed: they can be neither added nor removed.</summary>
    public DateTime? LockedUpto { get; set; }
}

public class DairyMember : TenantEntity
{
    public int Code { get; set; }
    public string Name { get; set; } = "";
    public string? Phone { get; set; }
    public string? Village { get; set; }
    public MilkType MilkType { get; set; } = MilkType.Cow;
    public string? UpiId { get; set; }
    public string? BankDetails { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>The dairy hands this to the member; entering it proves the account is theirs.</summary>
    public string LinkCode { get; set; } = "";
    public Guid? LinkedTenantId { get; set; }
    /// <summary>Most to hold back from one bill against an advance. Zero takes the whole advance back at once.</summary>
    public decimal Installment { get; set; }
}

/// <summary>Rate for milk at the base fat and SNF, and what each 0.1 above or below adds or removes.</summary>
public class DairyRate : TenantEntity
{
    public MilkType MilkType { get; set; } = MilkType.Cow;
    public DateTime EffectiveFrom { get; set; } = DateTime.Today;
    public decimal BaseFat { get; set; }
    public decimal BaseSnf { get; set; }
    public decimal BaseRate { get; set; }
    public decimal FatStep { get; set; }
    public decimal SnfStep { get; set; }
}

public class DairyCollection : TenantEntity
{
    public Guid MemberId { get; set; }
    public DateTime Date { get; set; }
    public MilkShift Shift { get; set; }
    public MilkType MilkType { get; set; }
    public decimal Litres { get; set; }
    public decimal Fat { get; set; }
    public decimal Snf { get; set; }
    public decimal Rate { get; set; }
    public decimal Amount { get; set; }
}

/// <summary>Anything besides milk that changes what the dairy owes a member.</summary>
public class DairyAdjustment : TenantEntity
{
    public Guid MemberId { get; set; }
    public DateTime Date { get; set; }
    public DairyAdjustKind Kind { get; set; }
    public decimal Amount { get; set; }
    public Guid? StockId { get; set; }
    public decimal Quantity { get; set; }
    public string? Note { get; set; }
}

/// <summary>Money paid to a member, or received from a milk customer. Exactly one of the two ids is set.</summary>
public class DairyPayment : TenantEntity
{
    public Guid? MemberId { get; set; }
    public Guid? CustomerId { get; set; }
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public string Mode { get; set; } = "Cash";
    public string? Note { get; set; }
}

/// <summary>A member asking the dairy for an advance or feed, or saying an entry is wrong. It lives in the dairy's books.</summary>
public class DairyRequest : TenantEntity
{
    public Guid MemberId { get; set; }
    public DairyRequestKind Kind { get; set; }
    public decimal Amount { get; set; }
    public string Message { get; set; } = "";
    public DairyRequestStatus Status { get; set; } = DairyRequestStatus.Pending;
    public string? Reply { get; set; }
    public DateTime? RepliedAtUtc { get; set; }
}

/// <summary>A household or shop that buys milk from the dairy every day.</summary>
public class DairyCustomer : TenantEntity
{
    public string Name { get; set; } = "";
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public decimal DailyLitres { get; set; }
    public decimal RatePerLitre { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>One customer's milk for one day. Zero litres records a holiday.</summary>
public class DairyDelivery : TenantEntity
{
    public Guid CustomerId { get; set; }
    public DateTime Date { get; set; }
    public decimal Litres { get; set; }
    public decimal Rate { get; set; }
    public decimal Amount { get; set; }
}

/// <summary>Milk sent to the union, and products or other things sold.</summary>
public class DairySale : TenantEntity
{
    public DateTime Date { get; set; }
    public DairySaleKind Kind { get; set; }
    public string Item { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal Amount { get; set; }
}

public class DairyExpense : TenantEntity
{
    public DateTime Date { get; set; }
    public DairyExpenseKind Kind { get; set; }
    public decimal Amount { get; set; }
    public string? Note { get; set; }
}

public class DairyStock : TenantEntity
{
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "kg";
    public decimal Quantity { get; set; }
    public decimal MinQuantity { get; set; }
    public decimal Price { get; set; }
}

public class DairyStockMove : TenantEntity
{
    public Guid StockId { get; set; }
    public DateTime Date { get; set; }
    /// <summary>Positive: came in. Negative: went out.</summary>
    public decimal Quantity { get; set; }
    public string? Note { get; set; }
}
