using System.ComponentModel.DataAnnotations;
using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public class CaseLine { public Guid? MedicineId { get; set; } public decimal? Quantity { get; set; } public decimal? Rate { get; set; } }
public record Customer(string Name, string? Phone, string? Village, decimal Due);
public record MedicinePage(List<VetMedicine> Rows, int Page, int Pages, string? Q);
public record ReminderPerson(string Name, string Phone, string Village, Guid? Account);
public record ReminderPage(List<string> Villages, string? Village, List<ReminderPerson> People, bool Verified, string Doctor);
public class CaseVm
{
    public Guid? VisitId { get; set; }
    public DateTime Date { get; set; } = IndiaTime.Now.Date;
    [Required(ErrorMessage = "Val.Required"), StringLength(80)] public string FarmerName { get; set; } = "";
    [RegularExpression(@"^\+?[0-9 ]{10,15}$", ErrorMessage = "Val.Invalid")] public string? FarmerPhone { get; set; }
    [StringLength(60)] public string? Village { get; set; }
    public Species Animal { get; set; } = Species.Cow;
    [StringLength(40)] public string? AnimalTag { get; set; }
    [Required(ErrorMessage = "Val.Required"), StringLength(120)] public string Disease { get; set; } = "";
    [StringLength(500)] public string? Treatment { get; set; }
    [Range(0, 1000000, ErrorMessage = "Val.Invalid")] public decimal? VisitFee { get; set; }
    [Range(0, 10000000, ErrorMessage = "Val.Invalid")] public decimal? Paid { get; set; }
    public bool ToKhata { get; set; }
    public DateTime? NextDate { get; set; }
    [StringLength(120)] public string? NextPurpose { get; set; }
    public List<CaseLine> Lines { get; set; } = new();
    public List<IFormFile>? Photo { get; set; }
}
public class PurchaseVm
{
    public DateTime Date { get; set; } = IndiaTime.Now.Date;
    public Guid? MedicineId { get; set; }
    [StringLength(100)] public string? NewMedicine { get; set; }
    public string Form { get; set; } = "Other";
    [Required(ErrorMessage = "Val.Required"), StringLength(80)] public string Supplier { get; set; } = "";
    [Range(0.01, 100000, ErrorMessage = "Val.Invalid")] public decimal Quantity { get; set; }
    [Range(0, 1000000, ErrorMessage = "Val.Invalid")] public decimal Rate { get; set; }
    [Range(0, 100000000, ErrorMessage = "Val.Invalid")] public decimal? Paid { get; set; }
    [Range(0, 1000000, ErrorMessage = "Val.Invalid")] public decimal? SellRate { get; set; }
    public DateTime? ExpiryDate { get; set; }
}
public record VetTotals(int Cases, decimal Billed, decimal Collected, decimal Purchases);

/// <summary>The vet's own books: medicine stock, purchases, treatments and bills. Every row belongs to the vet's account only.</summary>
[Authorize]
public class VetWorkController(AppDbContext db, ICurrentUser me, VetLedger ledger, VisitNotifier notify, VetAccountNotifier farmers) : Controller
{
    public static readonly string[] Forms = { "Tablet", "Bolus", "Injection", "Liquid", "Powder", "Ointment", "Vaccine", "Other" };

    async Task TopUpCatalogAsync()
    {
        // top up with any catalog entry this vet does not have yet (deleted rows count, so they are not brought back).
        // Matched by name and type: the same drug can be a bolus and an injection.
        var have = (await db.VetMedicines.IgnoreQueryFilters().Where(m => m.TenantId == me.TenantId).Select(m => new { m.Name, m.Form }).ToListAsync())
            .Select(m => $"{m.Name}|{m.Form}".ToLowerInvariant()).ToHashSet();
        var missing = VetCatalog.All.Where(c => !have.Contains($"{c.Name}|{c.Form}".ToLowerInvariant())).Select(c => new VetMedicine { Name = c.Name, Form = c.Form }).ToList();
        if (missing.Count > 0) { db.VetMedicines.AddRange(missing); await db.SaveChangesAsync(); }
    }

    async Task<List<VetMedicine>> MedicinesAsync()
    {
        await TopUpCatalogAsync();
        // what the vet has in stock comes first
        return (await db.VetMedicines.AsNoTracking().OrderBy(m => m.Name).ToListAsync()).OrderByDescending(m => m.Stock > 0).ToList();
    }

    // ---- medicines and purchases ----
    const int PerPage = 25;

    void Log(VetMedicine med, decimal change, string reason, string? note) =>
        db.VetStockLogs.Add(new VetStockLog { MedicineId = med.Id, MedicineName = med.Name, Date = IndiaTime.Now, Change = change, StockAfter = med.Stock, Reason = reason, Note = note });

    async Task<decimal?> MinStockAsync(Guid id) => (await db.VetStockAlerts.AsNoTracking().FirstOrDefaultAsync(a => a.MedicineId == id))?.MinStock;

    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Medicines(string? q, int page = 1)
    {
        await TopUpCatalogAsync();
        // only the four columns needed to search and order are read for every medicine; whole rows just for this page
        var all = (await db.VetMedicines.AsNoTracking().Select(m => new { m.Id, m.Name, m.Form, m.Stock }).ToListAsync()).OrderByDescending(m => m.Stock != 0).ThenBy(m => m.Name).ToList();
        foreach (var word in (q ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
            all = all.Where(m => m.Name.Contains(word, StringComparison.OrdinalIgnoreCase) || m.Form.Contains(word, StringComparison.OrdinalIgnoreCase)).ToList();
        var pages = Math.Max(1, (all.Count + PerPage - 1) / PerPage); page = Math.Clamp(page, 1, pages);
        var ids = all.Skip((page - 1) * PerPage).Take(PerPage).Select(m => m.Id).ToList();
        var rows = (await db.VetMedicines.AsNoTracking().Where(m => ids.Contains(m.Id)).ToListAsync()).OrderBy(m => ids.IndexOf(m.Id)).ToList();
        ViewBag.Min = (await db.VetStockAlerts.AsNoTracking().ToListAsync()).GroupBy(a => a.MedicineId).ToDictionary(g => g.Key, g => g.First().MinStock);
        ViewBag.Expiry = await db.VetExpiries.AsNoTracking().Where(x => !x.Cleared).OrderBy(x => x.ExpiryDate).ToListAsync();
        ViewBag.Photos = (await db.VetVisitPhotos.AsNoTracking().Where(p => ids.Contains(p.VisitId)).Select(p => p.VisitId).ToListAsync()).ToHashSet();
        return View(new MedicinePage(rows, page, pages, q));
    }

    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Medicine(Guid id)
    {
        var med = await db.VetMedicines.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id); if (med == null) return NotFound();
        ViewBag.Min = await MinStockAsync(id) ?? 0;
        ViewBag.HasPhoto = await db.VetVisitPhotos.AnyAsync(p => p.VisitId == id);
        ViewBag.Log = await db.VetStockLogs.AsNoTracking().Where(x => x.MedicineId == id).OrderByDescending(x => x.Date).PageAsync(HttpContext);
        return View(med);
    }

    /// <summary>Correct the stock to what is really on the shelf, change the price or warning level, or add a picture.</summary>
    [HttpPost, HasPermission(Modules2.Vets, "Manage"), RequestSizeLimit(9_000_000)]
    public async Task<IActionResult> Medicine(Guid id, decimal? stock, decimal? sellRate, decimal? minStock, string? note, List<IFormFile>? photo)
    {
        var med = await db.VetMedicines.FirstOrDefaultAsync(x => x.Id == id); if (med == null) return NotFound();
        var pictures = await VetLedger.ReadPhotosAsync(id, photo);
        if (pictures == null) { TempData["Err"] = "Vc.BadPhoto"; return RedirectToAction(nameof(Medicine), new { id }); }
        if (stock is < 0 or > 1_000_000 || sellRate is < 0 or > 1_000_000 || minStock is < 0 or > 100_000) { TempData["Err"] = "Val.Invalid"; return RedirectToAction(nameof(Medicine), new { id }); }
        if (stock != null && stock != med.Stock)
        {
            var change = stock.Value - med.Stock; med.Stock = stock.Value;
            Log(med, change, "Manual", note?.Trim() is { Length: > 0 } n ? n[..Math.Min(n.Length, 200)] : null);
        }
        if (sellRate != null) med.SellRate = sellRate.Value;
        if (minStock != null)
        {
            var alert = await db.VetStockAlerts.FirstOrDefaultAsync(a => a.MedicineId == id);
            if (minStock > 0) { if (alert == null) db.VetStockAlerts.Add(alert = new VetStockAlert { MedicineId = id }); alert.MinStock = minStock.Value; }
            else if (alert != null) db.VetStockAlerts.Remove(alert);
        }
        if (pictures.Count > 0)
        {
            db.VetVisitPhotos.RemoveRange(await db.VetVisitPhotos.Where(p => p.VisitId == id).ToListAsync()); // one picture per medicine
            db.VetVisitPhotos.Add(pictures[^1]);
        }
        await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved";
        return RedirectToAction(nameof(Medicine), new { id });
    }

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> ClearExpiry(Guid id)
    {
        var x = await db.VetExpiries.FirstOrDefaultAsync(v => v.Id == id); if (x == null) return NotFound();
        x.Cleared = true; await db.SaveChangesAsync(); return RedirectToAction(nameof(Medicines));
    }

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> AddMedicine(string? name, string form, decimal sellRate, decimal minStock)
    {
        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 100 || sellRate < 0 || minStock < 0 || minStock > 100000) TempData["Err"] = "Val.Invalid";
        else
        {
            var row = await db.VetMedicines.FirstOrDefaultAsync(m => m.Name == name);
            if (row == null) db.VetMedicines.Add(row = new VetMedicine { Name = name });
            row.Form = Forms.Contains(form) ? form : "Other"; if (sellRate > 0) row.SellRate = sellRate;
            var alert = await db.VetStockAlerts.FirstOrDefaultAsync(a => a.MedicineId == row.Id);
            if (minStock > 0) { if (alert == null) db.VetStockAlerts.Add(alert = new VetStockAlert { MedicineId = row.Id }); alert.MinStock = minStock; }
            else if (alert != null) db.VetStockAlerts.Remove(alert);
            await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved";
        }
        return RedirectToAction(nameof(Medicines));
    }

    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Purchases()
    {
        ViewBag.Medicines = await MedicinesAsync();
        ViewBag.Suppliers = await db.VetPurchases.AsNoTracking().Select(p => p.Supplier).Distinct().ToListAsync();
        ViewBag.Rows = await db.VetPurchases.AsNoTracking().OrderByDescending(p => p.Date).ThenByDescending(p => p.CreatedAtUtc).PageAsync(HttpContext);
        return View(new PurchaseVm());
    }

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Purchase(PurchaseVm m)
    {
        var name = m.NewMedicine?.Trim();
        VetMedicine? med = null;
        if (!string.IsNullOrEmpty(name)) med = await db.VetMedicines.FirstOrDefaultAsync(x => x.Name == name);
        else if (m.MedicineId != null) med = await db.VetMedicines.FirstOrDefaultAsync(x => x.Id == m.MedicineId);
        var total = Math.Round(m.Quantity * m.Rate, 2);
        if (!ModelState.IsValid || (med == null && string.IsNullOrEmpty(name)) || m.Paid > total) { TempData["Err"] = "Vw.CheckPurchase"; return RedirectToAction(nameof(Purchases)); }
        if (med == null) db.VetMedicines.Add(med = new VetMedicine { Name = name!, Form = Forms.Contains(m.Form) ? m.Form : "Other" });
        med.Stock += m.Quantity; if (m.SellRate > 0) med.SellRate = m.SellRate.Value;
        Log(med, m.Quantity, "Purchase", m.Supplier.Trim()); var paid = m.Paid ?? 0;
        var p = new VetPurchase { Date = m.Date, MedicineId = med.Id, MedicineName = med.Name, Supplier = m.Supplier.Trim(), Quantity = m.Quantity, Rate = m.Rate, Total = total, Paid = paid };
        db.VetPurchases.Add(p);
        if (m.ExpiryDate != null) db.VetExpiries.Add(new VetExpiry { PurchaseId = p.Id, MedicineId = med.Id, MedicineName = med.Name, ExpiryDate = m.ExpiryDate.Value.Date });
        if (total > paid) await KhataAsync(p.Supplier, null, null, PartyKind.Supplier, gave: false, total - paid, m.Date, $"{med.Name} × {m.Quantity:0.##}", $"vetbuy:{p.Id}");
        await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Purchases));
    }

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> DeletePurchase(Guid id)
    {
        var p = await db.VetPurchases.FirstOrDefaultAsync(x => x.Id == id); if (p == null) return NotFound();
        if (await db.VetMedicines.FirstOrDefaultAsync(x => x.Id == p.MedicineId) is { } med) { med.Stock -= p.Quantity; Log(med, -p.Quantity, "PurchaseDeleted", p.Supplier); }
        db.VetExpiries.RemoveRange(await db.VetExpiries.Where(x => x.PurchaseId == id).ToListAsync());
        db.VetPurchases.Remove(p); await RemoveKhataAsync($"vetbuy:{p.Id}");
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Purchases));
    }

    // ---- treatments and bills ----
    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Cases(string? q)
    {
        var cases = db.VetCases.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var like = "%" + q.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
            if (!db.Database.IsSqlServer()) like = "%" + q.Trim() + "%"; // brackets are a SQL Server escape only
            cases = cases.Where(c => EF.Functions.Like(c.FarmerName, like) || EF.Functions.Like(c.Disease, like) || EF.Functions.Like(c.FarmerPhone!, like) || EF.Functions.Like(c.Village!, like));
        }
        ViewBag.Q = q; return View(await cases.OrderByDescending(c => c.Date).ThenByDescending(c => c.CreatedAtUtc).PageAsync(HttpContext));
    }

    async Task Lists()
    {
        ViewBag.Medicines = await MedicinesAsync();
        var bills = await db.VetCases.AsNoTracking().OrderByDescending(c => c.Date).ThenByDescending(c => c.CreatedAtUtc).Take(1000).Select(c => new { c.FarmerName, c.FarmerPhone, c.Village }).ToListAsync();
        var parties = await db.KhataParties.AsNoTracking().Where(p => p.Kind == PartyKind.Customer).ToListAsync();
        var due = (await db.KhataEntries.AsNoTracking().ToListAsync()).GroupBy(e => e.PartyId).ToDictionary(g => g.Key, g => g.Sum(e => e.Gave ? e.Amount : -e.Amount));
        var people = parties.Select(p => { var bill = bills.FirstOrDefault(b => string.Equals(b.FarmerName, p.Name, StringComparison.OrdinalIgnoreCase)); return new Customer(p.Name, p.Phone ?? bill?.FarmerPhone, p.Village ?? bill?.Village, due.GetValueOrDefault(p.Id)); }).ToList();
        people.AddRange(bills.Where(b => parties.All(p => !string.Equals(p.Name.Trim(), b.FarmerName, StringComparison.OrdinalIgnoreCase))).GroupBy(b => b.FarmerName, StringComparer.OrdinalIgnoreCase).Select(g => new Customer(g.Key, g.First().FarmerPhone, g.First().Village, 0)));
        ViewBag.Customers = people.OrderBy(p => p.Name).ToList();
    }

    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Create(Guid? visitId)
    {
        await Lists();
        var vm = new CaseVm { ToKhata = true, VisitFee = await db.VetProfiles.Select(p => p.VisitFee).FirstOrDefaultAsync() };
        if (visitId != null && await db.VetVisits.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(v => v.Id == visitId && !v.IsDeleted && v.VetTenantId == me.TenantId) is { } v)
        { vm.VisitId = v.Id; vm.FarmerName = v.FarmerName; vm.FarmerPhone = v.FarmerPhone; vm.Village = v.Village; vm.Animal = v.Animal; vm.Treatment = v.Problem; }
        return View(vm);
    }

    // ---- fast billing: one screen, medicines by tapping; saved by the same rules as the full bill ----
    async Task QuickLists()
    {
        await Lists();
        var cases = await db.VetCases.AsNoTracking().OrderByDescending(c => c.Date).Take(500).ToListAsync();
        ViewBag.Diseases = cases.GroupBy(c => c.Disease).OrderByDescending(g => g.Count()).Take(6).Select(g => g.Key).ToList();
    }

    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Quick()
    {
        await QuickLists();
        return View(new CaseVm { ToKhata = true, VisitFee = await db.VetProfiles.Select(p => p.VisitFee).FirstOrDefaultAsync() });
    }

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Quick(CaseVm m)
    {
        var result = await Create(m);
        if (result is ViewResult) await QuickLists(); // shown again with what was typed
        return result;
    }

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Create(CaseVm m)
    {
        var photos = await VetLedger.ReadPhotosAsync(Guid.Empty, m.Photo);
        if (photos == null) ModelState.AddModelError(nameof(m.Photo), "Vc.BadPhoto");
        var lines = m.Lines.Where(l => l.MedicineId != null && l.Quantity > 0).Select(l => new { l.MedicineId, Quantity = l.Quantity!.Value, Rate = l.Rate ?? 0 }).ToList();
        var fee = m.VisitFee ?? 0; var paid = m.Paid ?? 0;
        var ids = lines.Select(l => l.MedicineId!.Value).ToList();
        var meds = await db.VetMedicines.Where(x => ids.Contains(x.Id)).ToListAsync();
        if (lines.Any(l => meds.All(x => x.Id != l.MedicineId) || l.Quantity > 100000 || l.Rate < 0 || l.Rate > 1000000)) ModelState.AddModelError("", "Val.Invalid");
        var medTotal = lines.Sum(l => Math.Round(l.Quantity * l.Rate, 2)); var total = medTotal + fee;
        if (paid > total) ModelState.AddModelError(nameof(m.Paid), "Vw.PaidTooMuch");
        if (m.NextDate != null && (m.NextDate.Value.Date <= m.Date.Date || m.NextDate.Value.Date > m.Date.AddYears(2))) ModelState.AddModelError(nameof(m.NextDate), "Val.Invalid");
        if (!ModelState.IsValid) { await Lists(); return View(m); }

        var c = new VetCase { Date = m.Date, FarmerName = m.FarmerName.Trim(), FarmerPhone = m.FarmerPhone?.Trim(), Village = m.Village?.Trim(), Animal = m.Animal, AnimalTag = m.AnimalTag, Disease = m.Disease.Trim(), Treatment = m.Treatment, VisitFee = fee, MedicineTotal = medTotal, Total = total, Paid = paid };
        db.VetCases.Add(c);
        foreach (var p in photos!) { p.VisitId = c.Id; db.VetVisitPhotos.Add(p); }
        foreach (var l in lines)
        {
            var med = meds.First(x => x.Id == l.MedicineId);
            med.Stock -= l.Quantity; // may go below zero when a purchase was not entered; the stock screen flags it
            Log(med, -l.Quantity, "Bill", c.FarmerName);
            db.VetCaseMedicines.Add(new VetCaseMedicine { CaseId = c.Id, MedicineId = med.Id, Name = med.Name, Quantity = l.Quantity, Rate = l.Rate, Amount = Math.Round(l.Quantity * l.Rate, 2) });
        }
        if (m.ToKhata && total > paid) await KhataAsync(c.FarmerName, c.FarmerPhone, c.Village, PartyKind.Customer, gave: true, total - paid, c.Date, c.Disease, $"vetcase:{c.Id}");
        Guid? billedFarmer = null;
        if (m.VisitId != null && await db.VetVisits.IgnoreQueryFilters().FirstOrDefaultAsync(v => v.Id == m.VisitId && !v.IsDeleted && v.VetTenantId == me.TenantId) is { } visit)
        { visit.Status = VisitStatus.Done; billedFarmer = visit.TenantId; db.VetBillLinks.Add(new VetBillLink { TenantId = visit.TenantId, CaseId = c.Id, VetTenantId = me.TenantId }); }
        if (m.NextDate != null)
            db.VetFollowUps.Add(new VetFollowUp { CaseId = c.Id, Date = m.NextDate.Value.Date, FarmerName = c.FarmerName, FarmerPhone = c.FarmerPhone, Village = c.Village, Animal = c.Animal, AnimalTag = c.AnimalTag,
                Purpose = string.IsNullOrWhiteSpace(m.NextPurpose) ? c.Disease : m.NextPurpose.Trim(), FarmerTenantId = await VetCareController.LinkedFarmerAsync(db, me.TenantId, c.FarmerPhone) });
        await db.SaveChangesAsync();
        var profile = await db.VetProfiles.AsNoTracking().FirstOrDefaultAsync();
        if (billedFarmer == null && profile?.IsVerified == true) billedFarmer = await ledger.FarmerWithPhoneAsync(c.FarmerPhone);
        if (billedFarmer != null) await farmers.TellAsync(billedFarmer.Value, $"bill:{c.Id}", "Vd.NewBill", $"{c.Disease} · ₹{c.Total:N0}");
        return RedirectToAction(nameof(Bill), new { id = c.Id });
    }

    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Bill(Guid id)
    {
        var c = await db.VetCases.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id); if (c == null) return NotFound();
        ViewBag.Lines = await db.VetCaseMedicines.AsNoTracking().Where(x => x.CaseId == id).ToListAsync();
        ViewBag.Vet = await db.VetProfiles.AsNoTracking().FirstOrDefaultAsync();
        ViewBag.PhotoCount = await db.VetVisitPhotos.CountAsync(x => x.VisitId == id);
        ViewBag.Upi = await Upi.ForAsync(db, me.TenantId, (ViewBag.Vet as VetProfile)?.Name, c.Total - c.Paid, $"Bill {c.Date:dd-MM-yyyy}");
        return View(c);
    }

    // ---- vaccination reminder to a whole village ----

    /// <summary>The farmers this doctor has billed or keeps an account for, with a mobile number, newest village first.</summary>
    async Task<List<ReminderPerson>> CustomersWithPhoneAsync()
    {
        var accounts = await ledger.FarmersByPhoneAsync();
        var bills = await db.VetCases.AsNoTracking().OrderByDescending(c => c.Date).Select(c => new { Name = c.FarmerName, Phone = c.FarmerPhone, c.Village }).ToListAsync();
        var parties = await db.KhataParties.AsNoTracking().Where(p => p.Kind == PartyKind.Customer).Select(p => new { p.Name, p.Phone, p.Village }).ToListAsync();
        return bills.Concat(parties).Select(x => (x.Name, Phone: VetLedger.Last10(x.Phone), Village: x.Village?.Trim() ?? "")).Where(x => x.Phone != "")
            .GroupBy(x => x.Phone).Select(g => new ReminderPerson(g.First().Name, g.Key, g.Select(x => x.Village).FirstOrDefault(v => v != "") ?? "",
                accounts.TryGetValue(g.Key, out var account) ? account : null))
            .OrderBy(x => x.Name).ToList();
    }

    [HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Reminder(string? village)
    {
        var all = await CustomersWithPhoneAsync();
        var villages = all.Select(x => x.Village).Where(v => v != "").Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(v => v).ToList();
        var people = village == null ? new() : all.Where(x => string.Equals(x.Village, village, StringComparison.OrdinalIgnoreCase)).ToList();
        var vet = await db.VetProfiles.AsNoTracking().FirstOrDefaultAsync();
        return View(new ReminderPage(villages, village, people, vet?.IsVerified == true, vet == null ? "" : $"{vet.Name}, {vet.Phone}"));
    }

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> Reminder(string? village, string? vaccine, DateTime? date, string? message)
    {
        vaccine = vaccine?.Trim(); message = message?.Trim();
        var today = IndiaTime.Now.Date;
        if (string.IsNullOrEmpty(village) || string.IsNullOrEmpty(vaccine) || vaccine.Length > 80 || date == null || date < today || date > today.AddYears(1) || message?.Length > 200)
        { TempData["Err"] = "Rem.Fill"; return RedirectToAction(nameof(Reminder), new { village }); }
        var vet = await db.VetProfiles.AsNoTracking().FirstOrDefaultAsync();
        // only an approved doctor may write into farmers' phones
        if (vet?.IsVerified != true) { TempData["Err"] = "Rem.NotVerified"; return RedirectToAction(nameof(Reminder), new { village }); }
        var body = $"{vaccine} · {date:dd-MM-yyyy} · {village}{(string.IsNullOrEmpty(message) ? "" : " · " + message)} — {vet.Name}, {vet.Phone}";
        var key = $"vacc:{me.TenantId:N}:{date:yyyyMMdd}:{Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(vaccine.ToUpperInvariant())))[..12]}";
        var sent = 0;
        foreach (var p in (await CustomersWithPhoneAsync()).Where(x => x.Account != null && string.Equals(x.Village, village, StringComparison.OrdinalIgnoreCase)))
        {
            // pressing the button twice must not disturb anyone twice
            if (await db.Notifications.IgnoreQueryFilters().AnyAsync(n => n.TenantId == p.Account && n.DedupeKey == key)) continue;
            await notify.NotifyAsync(p.Account!.Value, key, "Rem.Title", body); sent++;
        }
        TempData["ok"] = "Common.Saved"; TempData["Sent"] = sent;
        return RedirectToAction(nameof(Reminder), new { village, vaccine, date = date.Value.ToString("yyyy-MM-dd"), message });
    }

    [HttpPost, HasPermission(Modules2.Vets, "Manage")]
    public async Task<IActionResult> DeleteCase(Guid id)
    {
        var c = await db.VetCases.FirstOrDefaultAsync(x => x.Id == id); if (c == null) return NotFound();
        // who was told about this bill, found before it is gone
        var farmer = (await db.VetBillLinks.IgnoreQueryFilters().FirstOrDefaultAsync(l => !l.IsDeleted && l.CaseId == id && l.VetTenantId == me.TenantId))?.TenantId;
        if (farmer == null && await db.VetProfiles.AnyAsync(v => v.IsVerified)) farmer = await ledger.FarmerWithPhoneAsync(c.FarmerPhone);
        foreach (var l in await db.VetCaseMedicines.Where(x => x.CaseId == id).ToListAsync())
        {
            if (await db.VetMedicines.FirstOrDefaultAsync(x => x.Id == l.MedicineId) is { } med) { med.Stock += l.Quantity; Log(med, l.Quantity, "BillDeleted", c.FarmerName); }
            db.VetCaseMedicines.Remove(l);
        }
        db.VetFollowUps.RemoveRange(await db.VetFollowUps.Where(x => x.CaseId == id).ToListAsync());
        db.VetVisitPhotos.RemoveRange(await db.VetVisitPhotos.Where(x => x.VisitId == id).ToListAsync());
        db.VetCases.Remove(c); await RemoveKhataAsync($"vetcase:{c.Id}");
        await db.SaveChangesAsync();
        if (farmer != null) await farmers.TellAsync(farmer.Value, $"act:vacct:{Guid.NewGuid():N}", "Vn.BillRemoved", $"{c.Disease} · ₹{c.Total:N0}");
        return RedirectToAction(nameof(Cases));
    }

    // ---- unpaid amounts go to the udhari vahi, so there is one place for dues ----
    async Task KhataAsync(string name, string? phone, string? village, PartyKind kind, bool gave, decimal amount, DateTime date, string note, string reference)
    {
        var parties = await db.KhataParties.Where(p => p.Kind == kind).ToListAsync();
        var party = parties.FirstOrDefault(p => (!string.IsNullOrEmpty(phone) && p.Phone == phone) || string.Equals(p.Name.Trim(), name, StringComparison.OrdinalIgnoreCase));
        if (party == null) db.KhataParties.Add(party = new KhataParty { Name = name, Phone = phone, Village = village, Kind = kind });
        db.KhataEntries.Add(new KhataEntry { PartyId = party.Id, Gave = gave, Amount = amount, Date = date, Note = note, ClientRequestId = reference });
    }

    async Task RemoveKhataAsync(string reference)
    {
        foreach (var e in await db.KhataEntries.Where(e => e.ClientRequestId == reference).ToListAsync()) db.KhataEntries.Remove(e);
    }

    public static async Task<VetTotals> TotalsAsync(AppDbContext db, DateTime from, DateTime to)
    {
        var cases = await db.VetCases.AsNoTracking().Where(c => c.Date >= from && c.Date < to).Select(c => new { c.Total, c.Paid }).ToListAsync();
        var buys = await db.VetPurchases.AsNoTracking().Where(p => p.Date >= from && p.Date < to).Select(p => p.Total).ToListAsync();
        return new(cases.Count, cases.Sum(c => c.Total), cases.Sum(c => c.Paid), buys.Sum());
    }
}
