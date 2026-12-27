using System.Globalization;
using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public record EditField(string Name, string Label, string Type, string? Value, List<(string Value, string Text)>? Options = null);
public record EditPage(string Kind, Guid Id, string Title, string Back, List<EditField> Fields);

/// <summary>
/// Correcting and removing records. Every query goes through the tenant filter, so only one's own rows are ever found.
/// Removing a spray, fertilizer, irrigation, harvest or sale also takes back its ledger entry and returns any stock used.
/// </summary>
[Authorize]
public class RecordsController(AppDbContext db, ICurrentUser me) : Controller
{
    static readonly Dictionary<string, (string Module, string Back)> Kinds = new()
    {
        ["spray"] = (Modules.Spray, "/Spray"), ["fert"] = (Modules.Fertilizer, "/Fertilizer"), ["irrigation"] = (Modules.Irrigation, "/Irrigation"),
        ["harvest"] = (Modules.Harvest, "/Harvest"), ["sale"] = (Modules.Sales, "/Sales"), ["diary"] = (Modules.Diary, "/Diary"), ["crop"] = (Modules.Crops, "/Crops"),
        ["item"] = (Modules.Inventory, "/Inventory"), ["worker"] = (Modules.Labour, "/Labour"), ["khata"] = (Modules2.Khata, "/Khata"),
        ["equipment"] = (Modules2.Equipment, "/Equipment/My"), ["product"] = (Modules2.Shops, "/Shops/My")
    };

    // removing one's own shop product is allowed to whoever may change it
    bool May(string module, string action) => me.HasPermission(module, action) || (module == Modules2.Shops && me.HasPermission(module, "Manage"));

    static string Num(decimal v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    static string? Day(DateTime? d) => d?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    [HttpPost]
    public async Task<IActionResult> Delete(string kind, Guid id)
    {
        if (!Kinds.TryGetValue(kind ?? "", out var k)) return NotFound();
        if (!May(k.Module, "Delete")) return Forbid();
        var back = k.Back; string? inUse = null;
        switch (kind)
        {
            case "spray":
                var spray = await db.SprayRecords.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id); if (spray == null) return NotFound();
                await ReturnStockAsync($"Spray {id}"); await DropLedgerAsync(TransactionSource.Spray, id); db.RemoveRange(spray.Items); db.Remove(spray); break;
            case "fert":
                var fert = await db.FertilizerRecords.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id); if (fert == null) return NotFound();
                await ReturnStockAsync($"Fertilizer {id}"); await DropLedgerAsync(TransactionSource.Fertilizer, id); db.RemoveRange(fert.Items); db.Remove(fert); break;
            case "irrigation":
                var water = await db.IrrigationRecords.FirstOrDefaultAsync(x => x.Id == id); if (water == null) return NotFound();
                await DropLedgerAsync(TransactionSource.Irrigation, id); db.Remove(water); break;
            case "harvest":
                var harvest = await db.HarvestRecords.FirstOrDefaultAsync(x => x.Id == id); if (harvest == null) return NotFound();
                await DropLedgerAsync(TransactionSource.Harvest, id); db.Remove(harvest); break;
            case "sale":
                var sale = await db.SaleRecords.FirstOrDefaultAsync(x => x.Id == id); if (sale == null) return NotFound();
                await DropLedgerAsync(TransactionSource.Sale, id); db.Remove(sale); break;
            case "diary":
                var note = await db.DiaryEntries.FirstOrDefaultAsync(x => x.Id == id); if (note == null) return NotFound();
                db.Remove(note); break;
            case "crop":
                var crop = await db.Crops.FirstOrDefaultAsync(x => x.Id == id); if (crop == null) return NotFound();
                if (await db.SprayRecords.AnyAsync(x => x.CropId == id) || await db.FertilizerRecords.AnyAsync(x => x.CropId == id) || await db.HarvestRecords.AnyAsync(x => x.CropId == id)
                    || await db.SaleRecords.AnyAsync(x => x.CropId == id) || await db.FinanceTransactions.AnyAsync(x => x.CropId == id) || await db.DiaryEntries.AnyAsync(x => x.CropId == id)) inUse = "Rec.CropInUse";
                else db.Remove(crop);
                break;
            case "item":
                var item = await db.InventoryItems.FirstOrDefaultAsync(x => x.Id == id); if (item == null) return NotFound();
                if (await db.StockMovements.AnyAsync(x => x.InventoryItemId == id) || await db.SprayRecords.AnyAsync(x => x.Items.Any(i => i.InventoryItemId == id)) || await db.FertilizerRecords.AnyAsync(x => x.Items.Any(i => i.InventoryItemId == id))) inUse = "Rec.ItemInUse";
                else db.Remove(item);
                break;
            case "worker":
                var worker = await db.Workers.FirstOrDefaultAsync(x => x.Id == id); if (worker == null) return NotFound();
                if (await db.Attendances.AnyAsync(x => x.WorkerId == id && x.PaidAmount < x.WageAmount)) inUse = "Rec.WorkerDue";
                else db.Remove(worker); // wages already paid stay in the ledger
                break;
            case "khata":
                var entry = await db.KhataEntries.FirstOrDefaultAsync(x => x.Id == id); if (entry == null) return NotFound();
                back = $"/Khata/Party/{entry.PartyId}"; db.Remove(entry); break;
            case "equipment":
                var listing = await db.EquipmentListings.FirstOrDefaultAsync(x => x.Id == id); if (listing == null) return NotFound();
                if (await db.EquipBookings.IgnoreQueryFilters().AnyAsync(b => !b.IsDeleted && b.ListingId == id && (b.Status == BookingStatus.Requested || b.Status == BookingStatus.Confirmed))) inUse = "Rec.Booked";
                else db.Remove(listing);
                break;
            case "product":
                var product = await db.ShopProducts.FirstOrDefaultAsync(x => x.Id == id); if (product == null) return NotFound();
                db.Remove(product); break;
        }
        if (inUse != null) TempData["Err"] = inUse;
        else { await db.SaveChangesAsync(); TempData["ok"] = "Rec.Removed"; }
        return LocalRedirect(back);
    }

    async Task DropLedgerAsync(TransactionSource source, Guid id) =>
        db.FinanceTransactions.RemoveRange(await db.FinanceTransactions.Where(t => t.Source == source && t.SourceId == id).ToListAsync());

    async Task ReturnStockAsync(string reference)
    {
        foreach (var used in await db.StockMovements.Where(m => m.Reference == reference && m.Type == StockMovementType.Consumption).ToListAsync())
        {
            var item = await db.InventoryItems.FirstOrDefaultAsync(i => i.Id == used.InventoryItemId); if (item == null) continue;
            item.StockQuantity += used.Quantity;
            db.StockMovements.Add(new StockMovement { InventoryItemId = item.Id, Type = StockMovementType.Adjustment, Quantity = used.Quantity, UnitCost = used.UnitCost, Reference = "Removed " + reference });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string kind, Guid id)
    {
        if (!Kinds.TryGetValue(kind ?? "", out var k)) return NotFound();
        if (!May(k.Module, "Edit")) return Forbid();
        var page = await PageAsync(kind!, id, k.Back);
        return page == null ? NotFound() : View(page);
    }

    async Task<EditPage?> PageAsync(string kind, Guid id, string back)
    {
        EditPage Page(string title, params EditField[] fields) => new(kind, id, title, back, fields.ToList());
        switch (kind)
        {
            case "diary":
                return await db.DiaryEntries.FirstOrDefaultAsync(x => x.Id == id) is not { } d ? null : Page("Nav.Diary",
                    new("Date", "Common.Date", "date", Day(d.Date)), new("Cost", "Common.Cost", "number", Num(d.Cost)), new("Notes", "Common.Notes", "text", d.Notes));
            case "crop":
                return await db.Crops.FirstOrDefaultAsync(x => x.Id == id) is not { } c ? null : Page("Nav.Crops",
                    new("Variety", "Crop.Variety", "text", c.Variety), new("Season", "Season", "text", c.Season), new("GrowthStage", "Crop.Stage", "text", c.GrowthStage),
                    new("SowingDate", "Crop.Sowing", "date", Day(c.SowingDate)), new("ExpectedHarvestDate", "Crop.Harvest", "date", Day(c.ExpectedHarvestDate)), new("IsActive", "Active", "check", c.IsActive ? "true" : ""));
            case "item":
                return await db.InventoryItems.FirstOrDefaultAsync(x => x.Id == id) is not { } i ? null : Page("Nav.Inventory",
                    new("Name", "Inv.Item", "text", i.Name), new("Unit", "Inv.Unit", "text", i.Unit), new("MinStock", "Inv.MinStock", "number", Num(i.MinStock)), new("Manufacturer", "Manufacturer", "text", i.Manufacturer));
            case "worker":
                return await db.Workers.FirstOrDefaultAsync(x => x.Id == id) is not { } w ? null : Page("Nav.Labour",
                    new("Name", "Common.Name", "text", w.Name), new("Phone", "Auth.Phone", "text", w.Phone), new("Rate", "Labour.Rate", "number", Num(w.Rate)), new("OvertimeRate", "Labour.Overtime", "number", Num(w.OvertimeRate)));
            case "khata":
                if (await db.KhataEntries.FirstOrDefaultAsync(x => x.Id == id) is not { } e) return null;
                return new EditPage(kind, id, "Nav.Khata", $"/Khata/Party/{e.PartyId}", new() {
                    new("Gave", "Khata.Direction", "select", e.Gave ? "true" : "false", new() { ("true", "Khata.Gave"), ("false", "Khata.Got") }),
                    new("Amount", "Rec.Amount", "number", Num(e.Amount)), new("Date", "Common.Date", "date", Day(e.Date)), new("Note", "Common.Notes", "text", e.Note) });
            case "equipment":
                return await db.EquipmentListings.FirstOrDefaultAsync(x => x.Id == id) is not { } q ? null : Page("Nav.Equipment",
                    new("Title", "Common.Name", "text", q.Title), new("ServiceArea", "Rec.Area", "text", q.ServiceArea), new("RatePerHour", "₹/hr", "number", Num(q.RatePerHour)), new("RatePerDay", "₹/day", "number", Num(q.RatePerDay)),
                    new("Description", "Common.Notes", "text", q.Description), new("IsActive", "Active", "check", q.IsActive ? "true" : ""));
            case "product":
                return await db.ShopProducts.FirstOrDefaultAsync(x => x.Id == id) is not { } p ? null : Page("Product",
                    new("Name", "Common.Name", "text", p.Name), new("Manufacturer", "Manufacturer", "text", p.Manufacturer), new("ActiveIngredient", "Active ingredient", "text", p.ActiveIngredient),
                    new("PackSize", "Rec.Pack", "number", Num(p.PackSize)), new("PackUnit", "Unit", "text", p.PackUnit), new("Mrp", "MRP", "number", Num(p.Mrp)), new("Price", "Price", "number", Num(p.Price)), new("InStock", "in stock", "check", p.InStock ? "true" : ""));
            default: return null;
        }
    }

    [HttpPost, ActionName("Edit")]
    public async Task<IActionResult> Save(string kind, Guid id)
    {
        if (!Kinds.TryGetValue(kind ?? "", out var k)) return NotFound();
        if (!May(k.Module, "Edit")) return Forbid();
        var bad = false; var back = k.Back;
        var form = Request.Form;
        string? Text(string n, int max = 200) => form[n].ToString().Trim() is { Length: > 0 } v ? v[..Math.Min(v.Length, max)] : null;
        string Need(string n) { var v = Text(n); if (v == null) bad = true; return v ?? ""; }
        decimal Money(string n) { if (decimal.TryParse(form[n], NumberStyles.Number, CultureInfo.InvariantCulture, out var v) && v >= 0 && v <= 1_000_000_000) return v; bad = true; return 0; }
        DateTime? Date(string n) => DateTime.TryParseExact(form[n], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var v) && v.Year >= 2000 ? v : null;
        bool On(string n) => form[n] == "true";
        switch (kind)
        {
            case "diary":
                var d = await db.DiaryEntries.FirstOrDefaultAsync(x => x.Id == id); if (d == null) return NotFound();
                if (Date("Date") is { } when) d.Date = when; else bad = true; d.Cost = Money("Cost"); d.Notes = Text("Notes", 1000); break;
            case "crop":
                var c = await db.Crops.FirstOrDefaultAsync(x => x.Id == id); if (c == null) return NotFound();
                c.Variety = Text("Variety"); c.Season = Text("Season"); c.GrowthStage = Text("GrowthStage") ?? c.GrowthStage; c.SowingDate = Date("SowingDate"); c.ExpectedHarvestDate = Date("ExpectedHarvestDate"); c.IsActive = On("IsActive"); break;
            case "item":
                var i = await db.InventoryItems.FirstOrDefaultAsync(x => x.Id == id); if (i == null) return NotFound();
                i.Name = Need("Name"); i.Unit = Need("Unit"); i.MinStock = Money("MinStock"); i.Manufacturer = Text("Manufacturer"); break;
            case "worker":
                var w = await db.Workers.FirstOrDefaultAsync(x => x.Id == id); if (w == null) return NotFound();
                w.Name = Need("Name"); w.Phone = Text("Phone", 15); w.Rate = Money("Rate"); w.OvertimeRate = Money("OvertimeRate"); if (w.Rate <= 0) bad = true; break;
            case "khata":
                var e = await db.KhataEntries.FirstOrDefaultAsync(x => x.Id == id); if (e == null) return NotFound();
                e.Gave = form["Gave"] == "true"; e.Amount = Money("Amount"); if (e.Amount <= 0) bad = true; if (Date("Date") is { } on) e.Date = on; else bad = true; e.Note = Text("Note");
                back = $"/Khata/Party/{e.PartyId}"; break;
            case "equipment":
                var q = await db.EquipmentListings.FirstOrDefaultAsync(x => x.Id == id); if (q == null) return NotFound();
                q.Title = Need("Title"); q.ServiceArea = Text("ServiceArea"); q.RatePerHour = Money("RatePerHour"); q.RatePerDay = Money("RatePerDay"); q.Description = Text("Description", 1000); q.IsActive = On("IsActive"); break;
            case "product":
                var p = await db.ShopProducts.FirstOrDefaultAsync(x => x.Id == id); if (p == null) return NotFound();
                var old = p.Price;
                p.Name = Need("Name"); p.Manufacturer = Text("Manufacturer"); p.ActiveIngredient = Text("ActiveIngredient"); p.PackSize = Money("PackSize"); p.PackUnit = Need("PackUnit"); p.Mrp = Money("Mrp"); p.Price = Money("Price"); p.InStock = On("InStock");
                if (p.Price <= 0 || (p.Mrp > 0 && p.Price > p.Mrp)) bad = true;
                if (!bad && p.Price != old) { p.PriceUpdatedUtc = DateTime.UtcNow; db.PriceHistories.Add(new PriceHistory { ShopProductId = p.Id, Price = p.Price }); }
                break;
            default: return NotFound();
        }
        if (bad) { TempData["Err"] = "Val.Invalid"; return RedirectToAction(nameof(Edit), new { kind, id }); }
        await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return LocalRedirect(back);
    }
}
