using System.Globalization;
using System.Text;
using System.Text.Json;
using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

[Authorize]
public class DocumentsController(AppDbContext db, ICurrentUser me, PlanService plans, IWebHostEnvironment env, IConfiguration cfg) : Controller
{
    static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png", ".webp" };
    const long MaxFile = 5 * 1024 * 1024;
    string Root => Path.Combine(cfg["Storage:Root"] ?? Path.Combine(env.ContentRootPath, "App_Data", "uploads"), me.TenantId.ToString("N"));

    [HasPermission(Modules2.Documents, "View")]
    public async Task<IActionResult> Index(DocCategory? category)
    {
        var all = (await db.DocumentFiles.AsNoTracking().ToListAsync()).OrderByDescending(d => d.CreatedAtUtc).ToList();
        var plan = await plans.GetPlanAsync(me.TenantId); ViewBag.UsedMb = all.Sum(d => d.SizeBytes) / 1048576.0; ViewBag.LimitMb = plan?.StorageMb ?? 0; ViewBag.Category = category;
        return View(category == null ? all : all.Where(d => d.Category == category).ToList());
    }

    [HttpPost, HasPermission(Modules2.Documents, "Add"), RequestSizeLimit(6_000_000)]
    public async Task<IActionResult> Upload(IFormFile? file, DocCategory category, string? note)
    {
        if (file == null || file.Length == 0) { TempData["Err"] = "Choose a file."; return RedirectToAction(nameof(Index)); }
        if (file.Length > MaxFile) { TempData["Err"] = "File is larger than 5 MB."; return RedirectToAction(nameof(Index)); }
        var ext = Path.GetExtension(file.FileName); if (!Allowed.Contains(ext)) { TempData["Err"] = "Only PDF, JPG, PNG or WebP files are allowed."; return RedirectToAction(nameof(Index)); }
        using var ms = new MemoryStream(); await file.CopyToAsync(ms); var bytes = ms.ToArray();
        var mime = FileSniffer.IsPdf(bytes) ? "application/pdf" : FileSniffer.ImageMime(bytes);
        if (mime == null || (ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase) != (mime == "application/pdf"))) { TempData["Err"] = "File content does not match its type."; return RedirectToAction(nameof(Index)); }
        var plan = await plans.GetPlanAsync(me.TenantId); var used = await db.DocumentFiles.SumAsync(d => (long?)d.SizeBytes) ?? 0;
        if (plan != null && used + bytes.Length > plan.StorageMb * 1048576L) { TempData["Err"] = "Storage quota exceeded. Delete files or upgrade."; return RedirectToAction(nameof(Index)); }
        Directory.CreateDirectory(Root); var stored = Guid.NewGuid().ToString("N") + (mime == "application/pdf" ? ".pdf" : mime == "image/png" ? ".png" : mime == "image/webp" ? ".webp" : ".jpg");
        await System.IO.File.WriteAllBytesAsync(Path.Combine(Root, stored), bytes);
        var safeName = Path.GetFileName(file.FileName); if (safeName.Length > 120) safeName = safeName[^120..];
        db.DocumentFiles.Add(new DocumentFile { FileName = safeName, StoredName = stored, ContentType = mime, SizeBytes = bytes.Length, Category = category, Note = note?.Length > 300 ? note[..300] : note });
        await db.SaveChangesAsync(); TempData["Ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }

    /// <summary>Authorised download: the record is looked up through the tenant query filter, so another tenant's id is a 404; the stored path is never user-controlled.</summary>
    [HasPermission(Modules2.Documents, "View")]
    public async Task<IActionResult> Download(Guid id)
    {
        var d = await db.DocumentFiles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id); if (d == null) return NotFound();
        var path = Path.Combine(Root, Path.GetFileName(d.StoredName)); if (!System.IO.File.Exists(path)) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff"; return PhysicalFile(path, d.ContentType, d.FileName);
    }

    [HttpPost, HasPermission(Modules2.Documents, "Delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var d = await db.DocumentFiles.FirstOrDefaultAsync(x => x.Id == id); if (d == null) return NotFound();
        var path = Path.Combine(Root, Path.GetFileName(d.StoredName)); if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        db.DocumentFiles.Remove(d); await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }
}

public class HelpController : Controller { [AllowAnonymous] public IActionResult Index() => View(); }

[Authorize]
public class PrivacyController(AppDbContext db, ICurrentUser me, UserManager<AppUser> um, SignInManager<AppUser> sm) : Controller
{
    public IActionResult Index() => View();

    /// <summary>Data portability: a JSON export of the signed-in user's own tenant data (finance, farms, crops, diary).</summary>
    [HttpPost]
    public async Task<IActionResult> Export()
    {
        var data = new
        {
            exportedUtc = DateTime.UtcNow,
            farms = await db.Farms.AsNoTracking().Select(f => new { f.Name, f.Village, f.District, f.AreaAcres }).ToListAsync(),
            transactions = await db.FinanceTransactions.AsNoTracking().Select(t => new { t.Date, t.Type, t.Category, t.Amount, t.PaidAmount, t.Description }).ToListAsync(),
            diary = await db.DiaryEntries.AsNoTracking().Select(d => new { d.Date, d.Type, d.Cost, d.Notes }).ToListAsync(),
            inventory = await db.InventoryItems.AsNoTracking().Select(i => new { i.Name, i.StockQuantity }).ToListAsync()
        };
        return File(JsonSerializer.SerializeToUtf8Bytes(data, new JsonSerializerOptions { WriteIndented = true }), "application/json", "krushimitra-export.json");
    }

    /// <summary>Account deletion requires the current password. Deactivates sign-in and anonymises the profile; financial rows stay in the tenant for its other users.</summary>
    [HttpPost]
    public async Task<IActionResult> Delete(string password)
    {
        var u = await um.FindByIdAsync((me.UserId ?? Guid.Empty).ToString()); if (u == null) return NotFound();
        if (!await um.CheckPasswordAsync(u, password ?? "")) { TempData["Err"] = "Password is incorrect."; return RedirectToAction(nameof(Index)); }
        if (await um.IsInRoleAsync(u, Roles.SuperAdmin)) { TempData["Err"] = "The platform administrator account cannot be deleted here."; return RedirectToAction(nameof(Index)); }
        u.FullName = "Deleted user"; u.Email = $"deleted-{u.Id:N}@deleted.invalid"; u.UserName = u.Email; u.NormalizedEmail = u.Email.ToUpperInvariant(); u.NormalizedUserName = u.NormalizedEmail; u.PhoneNumber = null; u.SmsOptIn = false;
        db.VetProfiles.RemoveRange(await db.VetProfiles.Where(x => x.TenantId == u.TenantId).ToListAsync());
        // visit requests carry the person's name and phone: close them and drop those details
        foreach (var v in await db.VetVisits.IgnoreQueryFilters().Where(x => x.TenantId == u.TenantId || x.VetTenantId == u.TenantId).ToListAsync())
        {
            if (v.Status is VisitStatus.Requested or VisitStatus.Accepted) v.Status = VisitStatus.Cancelled;
            if (v.TenantId == u.TenantId) { v.FarmerName = "Deleted user"; v.FarmerPhone = ""; v.Village = null; v.Problem = ""; }
        }
        foreach (var x in await db.VetPayments.IgnoreQueryFilters().Where(x => x.TenantId == u.TenantId).ToListAsync()) { x.FarmerName = "Deleted user"; x.FarmerPhone = null; x.Note = null; }
        // a vet leaving stops the reminders tied to their records; a farmer leaving is unlinked and their photos removed
        foreach (var x in await db.VetFollowUps.IgnoreQueryFilters().Where(x => x.TenantId == u.TenantId || x.FarmerTenantId == u.TenantId).ToListAsync()) { x.FarmerTenantId = null; if (x.TenantId == u.TenantId) x.Done = true; }
        foreach (var x in await db.VetInseminations.IgnoreQueryFilters().Where(x => x.TenantId == u.TenantId || x.FarmerTenantId == u.TenantId).ToListAsync()) x.FarmerTenantId = null;
        db.VetVisitPhotos.RemoveRange(await db.VetVisitPhotos.IgnoreQueryFilters().Where(x => x.TenantId == u.TenantId).ToListAsync());
        db.PushSubscriptions.RemoveRange(await db.PushSubscriptions.Where(x => x.UserId == u.Id).ToListAsync()); await db.SaveChangesAsync();
        u.LockoutEnabled = true; u.LockoutEnd = DateTimeOffset.MaxValue; await um.UpdateAsync(u); await um.UpdateSecurityStampAsync(u);
        await sm.SignOutAsync(); return Redirect("/Account/Login");
    }
}

[Authorize]
public class AdminToolsController(AppDbContext db, IConfiguration cfg, Microsoft.Extensions.Options.IOptions<RazorpayOptions> rz, AiProviderChain ai, MarketDataService mkt) : Controller
{
    [HasPermission(Modules.Admin, "View"), HttpGet("Admin/Coupons")]
    public async Task<IActionResult> Coupons() => View("~/Views/Admin/Coupons.cshtml", (await db.Coupons.ToListAsync()).OrderByDescending(c => c.CreatedAtUtc).ToList());

    [HttpPost("Admin/Coupons"), HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> AddCoupon(string code, int percent, int maxUses, int days)
    {
        code = (code ?? "").Trim().ToUpperInvariant();
        if (code.Length is < 3 or > 30 || !code.All(char.IsLetterOrDigit) || percent is < 1 or > 100 || maxUses is < 1 or > 100000 || days is < 1 or > 730) { TempData["Err"] = "Code 3-30 letters/digits, percent 1-100, uses 1-100000, days 1-730."; return RedirectToAction(nameof(Coupons)); }
        if (await db.Coupons.AnyAsync(c => c.Code == code)) { TempData["Err"] = "Code already exists."; return RedirectToAction(nameof(Coupons)); }
        db.Coupons.Add(new Coupon { Code = code, Percent = percent, MaxUses = maxUses, ValidTill = DateTime.UtcNow.AddDays(days) }); await db.SaveChangesAsync(); return RedirectToAction(nameof(Coupons));
    }

    [HttpPost("Admin/Coupons/Toggle"), HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> ToggleCoupon(Guid id) { var c = await db.Coupons.FirstOrDefaultAsync(x => x.Id == id); if (c == null) return NotFound(); c.IsActive = !c.IsActive; await db.SaveChangesAsync(); return RedirectToAction(nameof(Coupons)); }

    /// <summary>Read-only integration status. Secrets live in configuration/env and are never displayed.</summary>
    [HasPermission(Modules.Admin, "View"), HttpGet("Admin/Settings")]
    public IActionResult Settings()
    {
        ViewBag.Items = new List<(string, bool, string)>
        {
            ("Razorpay payments", rz.Value.IsConfigured, rz.Value.IsConfigured ? (rz.Value.IsTest ? "test mode" : "live mode") + (string.IsNullOrEmpty(rz.Value.WebhookSecret) ? " — webhook secret missing" : "") : "set Razorpay:KeyId / KeySecret / WebhookSecret"),
            ("AI providers", ai.IsConfigured, ai.IsConfigured ? string.Join(", ", ai.Providers.Select(p => p.Name)) : "set Ai:Providers (Gemini, OpenAI-compatible or local Ollama)"),
            ("Mandi prices (data.gov.in)", mkt.IsConfigured, mkt.IsConfigured ? "key present" : "set MarketData:ApiKey"),
            ("Weather (Open-Meteo)", true, "no key needed"),
            ("Server-side SMS gateway", false, "not integrated — the SMS composer opens the user's own phone app"),
            ("WhatsApp / push notifications", false, "not implemented"),
            ("Database", true, cfg["Database:Provider"] ?? "Sqlite")
        }; return View("~/Views/Admin/Settings.cshtml");
    }
}
