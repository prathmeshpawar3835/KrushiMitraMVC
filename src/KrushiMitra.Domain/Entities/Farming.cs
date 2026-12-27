using KrushiMitra.Domain.Common;

namespace KrushiMitra.Domain.Entities;

public class Farm : TenantEntity
{
    public string Name { get; set; } = "";
    public string? SurveyNumber { get; set; }
    public string? Village { get; set; }
    public string? Taluka { get; set; }
    public string? District { get; set; }
    public LandOwnership Ownership { get; set; } = LandOwnership.Owned;
    public decimal AreaAcres { get; set; }
    public string? SoilType { get; set; }
    public string? IrrigationSource { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public decimal AnnualBudget { get; set; }
    public string? Notes { get; set; }
    public List<Plot> Plots { get; set; } = new();
}

public class Plot : TenantEntity
{
    public Guid FarmId { get; set; }
    public Farm? Farm { get; set; }
    public string Name { get; set; } = "";
    public decimal AreaAcres { get; set; }
    public string? SoilType { get; set; }
}

public class CropMaster : BaseEntity
{
    public string NameMr { get; set; } = "";
    public string NameHi { get; set; } = "";
    public string NameEn { get; set; } = "";
    public string? Category { get; set; }
}

public class Crop : TenantEntity
{
    public Guid PlotId { get; set; }
    public Plot? Plot { get; set; }
    public Guid CropMasterId { get; set; }
    public CropMaster? CropMaster { get; set; }
    public string? Variety { get; set; }
    public string? Season { get; set; }
    public DateTime? SowingDate { get; set; }
    public DateTime? ExpectedHarvestDate { get; set; }
    public int? PlantCount { get; set; }
    public decimal ExpectedYieldKg { get; set; }
    public string GrowthStage { get; set; } = "Planned";
    public bool IsActive { get; set; } = true;
}

public class DiaryEntry : TenantEntity
{
    public DateTime Date { get; set; } = DateTime.Today;
    public Guid? PlotId { get; set; }
    public Guid? CropId { get; set; }
    public ActivityType Type { get; set; }
    public decimal Cost { get; set; }
    public decimal? Quantity { get; set; }
    public string? Notes { get; set; }
    /// <summary>Client-generated key so offline retries never create duplicates.</summary>
    public string? ClientRequestId { get; set; }
}
