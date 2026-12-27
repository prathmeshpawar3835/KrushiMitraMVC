using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Application.Calculators;
using KrushiMitra.Persistence;
using KrushiMitra.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public record DashboardVm(int Farms, decimal Acres, int ActiveCrops, decimal Expenses, decimal Income, decimal Pending, int LowStock,
    List<(string Label, decimal Value)> ByCategory, List<(string Month, decimal Expense, decimal Income)> Monthly);

[Authorize]
public class HomeController(AppDbContext db, UserManager<AppUser> users, ICurrentUser me) : Controller
{
    [KrushiMitra.Web.Security.HasPermission(Modules.Dashboard, "View")]
    public async Task<IActionResult> Index()
    {
        if (me.IsSuperAdmin) return LocalRedirect("/Admin");
        var kind = await db.Tenants.IgnoreQueryFilters().Where(t => t.Id == me.TenantId).Select(t => t.Kind).FirstOrDefaultAsync();
        var workspace = kind switch { TenantKind.Shop => "/Shops/My", TenantKind.Trader => "/Marketplace", TenantKind.Expert => "/Experts/Inbox", TenantKind.EquipmentProvider => "/Equipment/My", TenantKind.Vet => "/Vets/Home", TenantKind.Dairy => me.HasPermission(Modules2.Dairy, "Manage") ? "/Dairy" : "/Dairy/Collect", _ => null };
        if (workspace != null) return LocalRedirect(workspace);
        var farms = await db.Farms.AsNoTracking().Select(f => f.AreaAcres).ToListAsync();
        var tx = await db.FinanceTransactions.AsNoTracking().Select(t => new { t.Type, t.Category, t.Amount, t.PaidAmount, t.Date }).ToListAsync();
        var exp = tx.Where(t => t.Type == TransactionType.Expense).ToList();
        var byCat = exp.GroupBy(t => t.Category).Select(g => (g.Key?.ToString() ?? "Other", g.Sum(x => x.Amount))).OrderByDescending(x => x.Item2).Take(6).ToList();
        var months = Enumerable.Range(0, 6).Select(i => DateTime.Today.AddMonths(-5 + i)).Select(m => (
            m.ToString("MMM yy"), tx.Where(t => t.Type == TransactionType.Expense && t.Date.Year == m.Year && t.Date.Month == m.Month).Sum(t => t.Amount),
            tx.Where(t => t.Type == TransactionType.Income && t.Date.Year == m.Year && t.Date.Month == m.Month).Sum(t => t.Amount))).ToList();
        var vm = new DashboardVm(farms.Count, farms.Sum(), await db.Crops.CountAsync(c => c.IsActive),
            exp.Sum(t => t.Amount), tx.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount),
            exp.Sum(t => t.Amount - t.PaidAmount), await db.InventoryItems.CountAsync(i => i.StockQuantity <= i.MinStock && i.MinStock > 0), byCat, months);
        return View(vm);
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> SetLanguage(string culture, string? returnUrl)
    {
        var code = culture is "mr" or "hi" or "en" ? culture : "mr";
        var full = code == "mr" ? "mr-IN" : code == "hi" ? "hi-IN" : "en-IN";
        Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(full)),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), HttpOnly = true, SameSite = SameSiteMode.Lax, IsEssential = true });
        if (me.UserId is { } id && await users.FindByIdAsync(id.ToString()) is { } u) { u.Language = code; await users.UpdateAsync(u); }
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }

    [AllowAnonymous] public IActionResult Error() => View();
}

