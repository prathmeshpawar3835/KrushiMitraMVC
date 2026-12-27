using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Crud;

public static class CrudRegistry
{
    static Func<AppDbContext, Task<List<(string, string)>>> Animals => async db => (await db.Animals.AsNoTracking().Where(a => a.IsActive).OrderBy(a => a.TagNo).ToListAsync()).Select(a => (a.Id.ToString(), $"{a.TagNo} {a.Name} ({a.Species})")).ToList();
    static Func<AppDbContext, Task<List<(string, string)>>> Plots => async db => (await db.Plots.AsNoTracking().Include(p => p.Farm).OrderBy(p => p.Name).ToListAsync()).Select(p => (p.Id.ToString(), $"{p.Farm?.Name} / {p.Name}")).ToList();

    static Field[] LabFields(string kind) => new[] {
        new Field(nameof(LabTest.Date), "Report date", FK.Date, true), new Field(nameof(LabTest.PlotId), "Plot", FK.Select, false, Options: "plots"), new Field(nameof(LabTest.Laboratory), "Laboratory", FK.Text),
        new Field(nameof(LabTest.Ph), "pH", FK.Decimal, false, 0, 14), new Field(nameof(LabTest.Ec), "EC (dS/m)", FK.Decimal, false, 0, 1000),
        new Field(nameof(LabTest.OrganicCarbon), "Organic carbon %", FK.Decimal, false, 0, 100), new Field(nameof(LabTest.Nitrogen), "Nitrogen (N)", FK.Decimal, false, 0, 1e6),
        new Field(nameof(LabTest.Phosphorus), "Phosphorus (P)", FK.Decimal, false, 0, 1e6), new Field(nameof(LabTest.Potassium), "Potassium (K)", FK.Decimal, false, 0, 1e6),
        new Field(nameof(LabTest.Micronutrients), "Micronutrients", FK.Text, MaxLen: 300), new Field(nameof(LabTest.Observations), "Expert observations", FK.TextArea),
        new Field(nameof(LabTest.NextTestDate), "Next test due", FK.Date) };

    public static readonly IReadOnlyList<ICrudModule> All = new ICrudModule[]
    {
        LabModule("soil-tests", "Nav.Soil", LabKind.Soil, "🧫"), LabModule("water-tests", "Nav.Water", LabKind.Water, "💦"),
        new CrudModule<Animal> { Slug = "animals", Title = "Nav.Animals", Module = Modules2.Livestock, Icon = "🐄", Feature = "Livestock",
            Fields = new[] { new Field(nameof(Animal.TagNo), "Tag / ID", FK.Text, true, MaxLen: 40), new Field(nameof(Animal.Name), "Name", FK.Text), new Field(nameof(Animal.Species), "Species", FK.Enum, true, EnumType: typeof(Species)), new Field(nameof(Animal.Breed), "Breed", FK.Text), new Field(nameof(Animal.BirthDate), "Birth date", FK.Date), new Field(nameof(Animal.IsActive), "Active", FK.Bool) },
            ListColumns = new[] { "TagNo", "Name", "Species", "Breed", "IsActive" }, SearchFields = new[] { "TagNo", "Name", "Breed" }, Init = a => a.IsActive = true },
        new CrudModule<MilkRecord> { Slug = "milk", Title = "Nav.Milk", Module = Modules2.Livestock, Icon = "🥛", Feature = "Livestock",
            Fields = new[] { new Field(nameof(MilkRecord.AnimalId), "Animal", FK.Select, true, Options: "animals"), new Field(nameof(MilkRecord.Date), "Date", FK.Date, true), new Field(nameof(MilkRecord.Litres), "Litres", FK.Decimal, true, 0, 1000), new Field(nameof(MilkRecord.FatPercent), "Fat %", FK.Decimal, false, 0, 20), new Field(nameof(MilkRecord.SoldLitres), "Sold litres", FK.Decimal, false, 0, 1000), new Field(nameof(MilkRecord.RatePerLitre), "Rate ₹/L", FK.Decimal, false, 0, 1000) },
            ListColumns = new[] { "Date", "AnimalId", "Litres", "FatPercent", "SoldLitres", "RatePerLitre" }, OptionSources = { ["animals"] = Animals }, Order = q => q.OrderByDescending(m => m.Date) },
        new CrudModule<VetRecord> { Slug = "vet", Title = "Nav.Vet", Module = Modules2.Livestock, Icon = "💉", Feature = "Livestock",
            Fields = new[] { new Field(nameof(VetRecord.AnimalId), "Animal", FK.Select, true, Options: "animals"), new Field(nameof(VetRecord.Kind), "Type", FK.Enum, true, EnumType: typeof(VetKind)), new Field(nameof(VetRecord.Date), "Date", FK.Date, true), new Field(nameof(VetRecord.Description), "Details", FK.TextArea), new Field(nameof(VetRecord.Cost), "Cost ₹", FK.Decimal, false, 0, 1e9), new Field(nameof(VetRecord.NextDue), "Next due", FK.Date) },
            ListColumns = new[] { "Date", "AnimalId", "Kind", "Cost", "NextDue" }, OptionSources = { ["animals"] = Animals }, Order = q => q.OrderByDescending(m => m.Date) },
        new CrudModule<GovScheme> { Slug = "schemes", Title = "Nav.Schemes", Module = Modules2.Schemes, Icon = "🏛", Global = true,
            Fields = new[] { new Field(nameof(GovScheme.Name), "Scheme name", FK.Text, true, MaxLen: 200), new Field(nameof(GovScheme.Department), "Department", FK.Text), new Field(nameof(GovScheme.Description), "Description", FK.TextArea), new Field(nameof(GovScheme.Eligibility), "Eligibility (as published)", FK.TextArea), new Field(nameof(GovScheme.DocumentsRequired), "Documents required", FK.TextArea), new Field(nameof(GovScheme.Deadline), "Deadline", FK.Date), new Field(nameof(GovScheme.OfficialUrl), "Official website URL", FK.Text, true, MaxLen: 300), new Field(nameof(GovScheme.District), "District (blank = all)", FK.Text), new Field(nameof(GovScheme.LastUpdated), "Last updated", FK.Date, true), new Field(nameof(GovScheme.IsActive), "Active", FK.Bool) },
            ListColumns = new[] { "Name", "Department", "District", "Deadline", "LastUpdated" }, SearchFields = new[] { "Name", "Department", "District", "Description" }, Scope = q => q.Where(s => s.IsActive), Order = q => q.OrderBy(s => s.Name), Init = s => s.IsActive = true },
        new CrudModule<SupportTicket> { Slug = "tickets", Title = "Nav.Support", Module = Modules2.Support, Icon = "🎧",
            Fields = new[] { new Field(nameof(SupportTicket.Kind), "Type", FK.Enum, true, EnumType: typeof(TicketKind)), new Field(nameof(SupportTicket.Subject), "Subject", FK.Text, true, MaxLen: 150), new Field(nameof(SupportTicket.Message), "Message", FK.TextArea, true) },
            ListColumns = new[] { "Kind", "Subject", "Message" }, SearchFields = new[] { "Subject" } },
    };

    static ICrudModule LabModule(string slug, string title, LabKind kind, string icon) => new CrudModule<LabTest>
    {
        Slug = slug, Title = title, Module = Modules2.Soil, Icon = icon, Fields = LabFields(kind.ToString()),
        ListColumns = new[] { "Date", "Laboratory", "Ph", "Ec", "OrganicCarbon", "Nitrogen", "Phosphorus", "Potassium" },
        Scope = q => q.Where(t => t.Kind == kind), Init = t => t.Kind = kind, Order = q => q.OrderByDescending(t => t.Date),
        OptionSources = { ["plots"] = Plots }
    };

    public static ICrudModule? Find(string slug) => All.FirstOrDefault(m => m.Slug == slug);
}
