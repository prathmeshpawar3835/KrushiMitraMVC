using KrushiMitra.Domain.Common;

namespace KrushiMitra.Domain.Entities;

/// <summary>Single ledger for all money movement. Other modules link via Source/SourceId so nothing is counted twice.</summary>
public class FinanceTransaction : TenantEntity
{
    public DateTime Date { get; set; } = DateTime.Today;
    public TransactionType Type { get; set; }
    public ExpenseCategory? Category { get; set; }
    public TransactionSource Source { get; set; } = TransactionSource.Manual;
    public Guid? SourceId { get; set; }
    public Guid? FarmId { get; set; }
    public Guid? PlotId { get; set; }
    public Guid? CropId { get; set; }
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public PaymentMode Mode { get; set; } = PaymentMode.Cash;
    public Guid? SupplierId { get; set; }
    public string? Description { get; set; }
    public string? ClientRequestId { get; set; }
    public decimal Outstanding => Amount - PaidAmount;
}

public class HarvestRecord : TenantEntity
{
    public DateTime Date { get; set; } = DateTime.Today;
    public Guid CropId { get; set; }
    public Crop? Crop { get; set; }
    public decimal QuantityKg { get; set; }
    public decimal DamagedKg { get; set; }
    public decimal WastageKg { get; set; }
    public string? Grade { get; set; }
    public decimal LabourCost { get; set; }
    public string? BatchNumber { get; set; }
    public decimal NetKg => QuantityKg - DamagedKg - WastageKg;
}

public class SaleRecord : TenantEntity
{
    public DateTime Date { get; set; } = DateTime.Today;
    public Guid CropId { get; set; }
    public Guid? HarvestRecordId { get; set; }
    public SaleChannel Channel { get; set; }
    public string? BuyerName { get; set; }
    public decimal QuantityKg { get; set; }
    public decimal RatePerKg { get; set; }
    public decimal Commission { get; set; }
    public decimal Transport { get; set; }
    public decimal Packaging { get; set; }
    public decimal OtherDeductions { get; set; }
    public decimal PaidAmount { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public decimal Gross => QuantityKg * RatePerKg;
    public decimal NetAmount => Gross - Commission - Transport - Packaging - OtherDeductions;
    public Guid? FinanceTransactionId { get; set; }
}

public class Loan : TenantEntity
{
    public LoanKind Kind { get; set; }
    public string Lender { get; set; } = "";
    public decimal Principal { get; set; }
    public decimal AnnualInterestPercent { get; set; }
    public int TenureMonths { get; set; }
    public DateTime StartDate { get; set; } = DateTime.Today;
    public decimal Emi { get; set; }
    public decimal PrincipalPaid { get; set; }
    public int InstallmentsPaid { get; set; }
}

public class InsurancePolicy : TenantEntity
{
    public string PolicyNumber { get; set; } = "";
    public string Insurer { get; set; } = "";
    public Guid? CropId { get; set; }
    public decimal Premium { get; set; }
    public decimal SumInsured { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string ClaimStatus { get; set; } = "None";
}
