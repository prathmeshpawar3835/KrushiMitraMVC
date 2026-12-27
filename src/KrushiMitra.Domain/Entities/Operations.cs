using KrushiMitra.Domain.Common;

namespace KrushiMitra.Domain.Entities;

public class SprayRecord : TenantEntity
{
    public DateTime SprayDate { get; set; } = DateTime.Today;
    public Guid CropId { get; set; }
    public Crop? Crop { get; set; }
    public string? PestOrDisease { get; set; }
    public string? Reason { get; set; }
    public decimal AreaAcres { get; set; }
    public decimal WaterLiters { get; set; }
    public decimal LabourCost { get; set; }
    public decimal EquipmentCost { get; set; }
    public decimal TransportCost { get; set; }
    public decimal ProductCost { get; set; }
    public decimal TotalCost { get; set; }
    public string? Weather { get; set; }
    public string? Observations { get; set; }
    public DateTime? NextSprayDate { get; set; }
    public string? ClientRequestId { get; set; }
    public Guid? FinanceTransactionId { get; set; }
    public List<SprayItem> Items { get; set; } = new();
}

public class SprayItem : TenantEntity
{
    public Guid SprayRecordId { get; set; }
    public Guid InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }
    public string? BatchNumber { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public string? Dosage { get; set; }
}

public class FertilizerRecord : TenantEntity
{
    public DateTime Date { get; set; } = DateTime.Today;
    public Guid CropId { get; set; }
    public FertilizerKind Kind { get; set; }
    public decimal AreaAcres { get; set; }
    public decimal LabourCost { get; set; }
    public decimal ProductCost { get; set; }
    public decimal TotalCost { get; set; }
    public string? Notes { get; set; }
    public Guid? FinanceTransactionId { get; set; }
    public List<FertilizerItem> Items { get; set; } = new();
}

public class FertilizerItem : TenantEntity
{
    public Guid FertilizerRecordId { get; set; }
    public Guid InventoryItemId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
}

public class IrrigationRecord : TenantEntity
{
    public DateTime Date { get; set; } = DateTime.Today;
    public Guid PlotId { get; set; }
    public IrrigationMethod Method { get; set; }
    public WaterSourceKind Source { get; set; }
    public decimal DurationHours { get; set; }
    public decimal ElectricityUnits { get; set; }
    public decimal DieselLiters { get; set; }
    public decimal Cost { get; set; }
    public string? Notes { get; set; }
    public Guid? FinanceTransactionId { get; set; }
}

public class Worker : TenantEntity
{
    public string Name { get; set; } = "";
    public string? Phone { get; set; }
    public WageType WageType { get; set; } = WageType.Daily;
    public decimal Rate { get; set; }
    public decimal OvertimeRate { get; set; }
    public bool IsPermanent { get; set; }
}

public class Attendance : TenantEntity
{
    public Guid WorkerId { get; set; }
    public Worker? Worker { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public decimal UnitsWorked { get; set; } = 1; // days, hours or pieces depending on wage type
    public decimal OvertimeHours { get; set; }
    public decimal WageAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public Guid? PlotId { get; set; }
}

public class Supplier : TenantEntity
{
    public string Name { get; set; } = "";
    public string? Phone { get; set; }
    public string? Village { get; set; }
}

public class InventoryItem : TenantEntity
{
    public string Name { get; set; } = "";
    public InventoryCategory Category { get; set; }
    public string Unit { get; set; } = "kg";
    public string? Manufacturer { get; set; }
    public string? ActiveIngredient { get; set; }
    public decimal MinStock { get; set; }
    public decimal StockQuantity { get; set; }
    public decimal AverageCost { get; set; }
    public string? Barcode { get; set; }
}

public class StockMovement : TenantEntity
{
    public Guid InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }
    public StockMovementType Type { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public string? BatchNumber { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public Guid? SupplierId { get; set; }
    public string? Reference { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
}
