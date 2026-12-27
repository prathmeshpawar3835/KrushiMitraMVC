using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using KrushiMitra.Web.Services;
namespace KrushiMitra.Web.Controllers;

public record UserRow(AppUser U, string Roles);

/// <summary>Super Admin portal: users, dynamic role/permission matrix, subscription plans, audit log.
/// Every action requires the Admin module permission (Super Admin bypasses; no other seeded role has it).</summary>
[Authorize]
public partial class AdminController(AppDbContext db, RoleManager<AppRole> roles, UserManager<AppUser> users, Microsoft.Extensions.Localization.IStringLocalizer<KrushiMitra.Web.SharedResource> L) : Controller
{
    // ---- government schemes: fetched automatically, sent only after the administrator has checked them ----

    [HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> Schemes()
    {
        var all = await db.GovSchemes.AsNoTracking().OrderByDescending(g => g.CreatedAtUtc).Take(200).ToListAsync();
        var keys = all.ToDictionary(g => $"scheme:{g.Id}:new", g => g.Id);
        var names = keys.Keys.ToList();
        ViewBag.Sent = (await db.Notifications.IgnoreQueryFilters().Where(n => names.Contains(n.DedupeKey!)).Select(n => n.DedupeKey!).ToListAsync())
            .CountBy(k => k).ToDictionary(x => keys[x.Key], x => x.Value);
        return View(all);
    }

    [HttpPost, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> SchemesFetch([FromServices] Services.SchemeFeedService feed)
    {
        if (await feed.FetchAsync(HttpContext.RequestAborted) is { } added) TempData["Added"] = added; else TempData["Err"] = "Sch.NoFeed";
        return RedirectToAction(nameof(Schemes));
    }

    [HttpPost, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> SchemeSend(Guid id, string? name, string? description, DateTime? deadline, string? district)
    {
        var g = await db.GovSchemes.FirstOrDefaultAsync(x => x.Id == id); if (g == null) return NotFound();
        name = name?.Trim();
        var today = Services.IndiaTime.Now.Date;
        if (string.IsNullOrEmpty(name) || name.Length > 200 || description?.Length > 500 || district?.Length > 60 || deadline < today)
        { TempData["Err"] = "Val.Invalid"; return RedirectToAction(nameof(Schemes)); }
        g.Name = name; g.Description = description?.Trim(); g.Deadline = deadline; g.District = string.IsNullOrWhiteSpace(district) ? null : district.Trim();
        g.IsActive = true; g.LastUpdated = today;

        var key = $"scheme:{g.Id}:new";
        var had = (await db.Notifications.IgnoreQueryFilters().Where(n => n.DedupeKey == key).Select(n => n.TenantId).ToListAsync()).ToHashSet();
        var body = deadline == null ? g.Name : $"{g.Name} — {deadline:dd-MM-yyyy}";
        var titles = new Dictionary<string, string>();
        var previous = System.Globalization.CultureInfo.CurrentUICulture;
        try { foreach (var c in new[] { "mr", "hi", "en" }) { System.Globalization.CultureInfo.CurrentUICulture = new(c + "-IN"); titles[c] = L["Push.SchemeNew"].Value; } }
        finally { System.Globalization.CultureInfo.CurrentUICulture = previous; }
        var sent = 0;
        foreach (var p in await FarmersAsync())
        {
            if (had.Contains(p.TenantId) || !InDistrict(p, g.District)) continue;
            db.Notifications.Add(new Notification { TenantId = p.TenantId, Title = titles.GetValueOrDefault(p.Language ?? "mr", titles["mr"]), Body = body, Kind = "info", DedupeKey = key });
            sent++;
        }
        await db.SaveChangesAsync(); // phones are told by the reminder worker, within a few minutes and never at night
        TempData["Farmers"] = sent;
        return RedirectToAction(nameof(Schemes));
    }

    [HttpPost, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> SchemeRemove(Guid id)
    {
        var g = await db.GovSchemes.FirstOrDefaultAsync(x => x.Id == id); if (g == null) return NotFound();
        db.GovSchemes.Remove(g); await db.SaveChangesAsync();
        return RedirectToAction(nameof(Schemes));
    }

    [HasPermission(Modules.Admin, "View")]
    public async Task<IActionResult> Index()
    {
        var since = DateTime.UtcNow.AddDays(-30);
        ViewBag.Farmers = await db.Tenants.IgnoreQueryFilters().CountAsync(t => t.Kind == TenantKind.Farmer && !t.IsDeleted);
        ViewBag.NewFarmers = await db.Tenants.IgnoreQueryFilters().CountAsync(t => t.Kind == TenantKind.Farmer && !t.IsDeleted && t.CreatedAtUtc >= since);
        ViewBag.Users = await db.Users.CountAsync();
        ViewBag.OpenTickets = await db.SupportTickets.IgnoreQueryFilters().CountAsync(t => !t.IsDeleted && t.Status == TicketStatus.Open);
        var tenants = await db.Tenants.IgnoreQueryFilters().AsNoTracking().Where(t => !t.IsDeleted).Select(t => new { t.Kind, t.CreatedAtUtc }).ToListAsync();
        ViewBag.Kinds = tenants.GroupBy(t => t.Kind).Select(g => (g.Key, (decimal)g.Count())).ToList();
        ViewBag.Joined = KrushiMitra.Web.Services.ChartData.SixMonths(tenants, t => t.CreatedAtUtc, _ => 1m, _ => 0m, DateTime.UtcNow);
        ViewBag.Tickets = (await db.SupportTickets.IgnoreQueryFilters().Where(t => !t.IsDeleted).Select(t => t.Status).ToListAsync()).GroupBy(s => s).Select(g => (g.Key, (decimal)g.Count())).ToList();
        return View();
    }

    [HasPermission(Modules.Admin, "View")]
    public async Task<IActionResult> Users()
    {
        var list = await db.Users.AsNoTracking().OrderBy(u => u.Email).PageAsync(HttpContext);
        var rows = new List<UserRow>();
        foreach (var u in list) rows.Add(new UserRow(u, string.Join(", ", await users.GetRolesAsync(u))));
        ViewBag.Plans = (await db.SubscriptionPlans.AsNoTracking().Where(p => p.IsActive).ToListAsync()).Where(p => p.PriceInr > 0).OrderBy(p => p.Audience).ThenBy(p => p.PriceInr).ToList();
        ViewBag.Kinds = await db.Tenants.IgnoreQueryFilters().AsNoTracking().ToDictionaryAsync(t => t.Id, t => t.Kind);
        ViewBag.Ends = (await db.TenantSubscriptions.IgnoreQueryFilters().AsNoTracking().Include(s => s.Plan).Where(s => !s.IsDeleted).ToListAsync()).Where(s => s.Plan?.PriceInr > 0).GroupBy(s => s.TenantId).ToDictionary(g => g.Key, g => g.Max(s => s.EndUtc));
        return View(new DbPage<UserRow>(rows)); // only this page's users had their roles read
    }

    /// <summary>Which menus one user sees. Only menus their role already allows are offered; the role still limits what they can do.</summary>
    [HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> Menu(Guid id, [FromServices] MenuStore menus)
    {
        var (u, items) = await MenusOfAsync(id); if (u == null) return NotFound();
        ViewBag.User = u; ViewBag.Hidden = await menus.HiddenAsync(id);
        return View(items);
    }

    [HttpPost, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> Menu(Guid id, string[] show, [FromServices] MenuStore menus)
    {
        var (u, items) = await MenusOfAsync(id); if (u == null) return NotFound();
        await menus.SaveAsync(id, items.Select(n => n.Url).Where(url => url != "/" && !show.Contains(url)).ToList());
        TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Menu), new { id });
    }

    async Task<(AppUser?, NavItem[])> MenusOfAsync(Guid id)
    {
        var u = await users.FindByIdAsync(id.ToString());
        if (u == null || await users.IsInRoleAsync(u, Roles.SuperAdmin)) return (null, Array.Empty<NavItem>()); // the platform admin cannot be limited here
        var names = await users.GetRolesAsync(u);
        var ids = await db.Roles.Where(r => names.Contains(r.Name!)).Select(r => r.Id).ToListAsync();
        var granted = (await db.RolePermissions.IgnoreQueryFilters().Where(p => ids.Contains(p.RoleId) && !p.IsDeleted).Select(p => p.Module + "." + p.Action).ToListAsync()).ToHashSet();
        return (u, NavMenu.For((m, act) => granted.Contains(m + "." + act)));
    }

    [HttpPost, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> ToggleLock(Guid id)
    {
        var u = await users.FindByIdAsync(id.ToString()); if (u == null) return NotFound();
        if (await users.IsInRoleAsync(u, Roles.SuperAdmin)) return BadRequest(); // never lock out platform admins from here
        await users.SetLockoutEndDateAsync(u, u.LockoutEnd > DateTimeOffset.UtcNow ? null : DateTimeOffset.UtcNow.AddYears(100));
        await users.UpdateSecurityStampAsync(u); // invalidates existing sessions
        return RedirectToAction(nameof(Users));
    }

    [HasPermission(Modules.Roles, "View")]
    public async Task<IActionResult> RoleList() => View(await roles.Roles.AsNoTracking().OrderBy(r => r.Name).ToListAsync());

    [HttpPost, HasPermission(Modules.Roles, "Add")]
    public async Task<IActionResult> CreateRole(string name)
    {
        name = (name ?? "").Trim();
        if (name.Length is < 3 or > 60 || await roles.RoleExistsAsync(name)) return BadRequest();
        await roles.CreateAsync(new AppRole { Name = name, DisplayEn = name, DisplayMr = name, DisplayHi = name });
        return RedirectToAction(nameof(RoleList));
    }

    [HasPermission(Modules.Roles, "View")]
    public async Task<IActionResult> Permissions(Guid id)
    {
        var role = await roles.FindByIdAsync(id.ToString()); if (role == null) return NotFound();
        ViewBag.Role = role;
        ViewBag.Granted = (await db.RolePermissions.AsNoTracking().Where(p => p.RoleId == id).Select(p => p.Module + "." + p.Action).ToListAsync()).ToHashSet();
        return View();
    }

    [HttpPost, HasPermission(Modules.Roles, "Manage")]
    public async Task<IActionResult> Permissions(Guid id, string[] grant)
    {
        var role = await roles.FindByIdAsync(id.ToString()); if (role == null) return NotFound();
        if (role.Name == Roles.SuperAdmin) return BadRequest();
        // whitelist: only known module/action pairs can be stored
        var wanted = (grant ?? Array.Empty<string>()).Select(g => g.Split('.')).Where(p => p.Length == 2 && Modules.All.Contains(p[0]) && PermissionActions.All.Contains(p[1])).Select(p => $"{p[0]}.{p[1]}").ToHashSet();
        var existing = await db.RolePermissions.Where(p => p.RoleId == id).ToListAsync();
        foreach (var e in existing.Where(e => !wanted.Contains($"{e.Module}.{e.Action}"))) db.RolePermissions.Remove(e);
        foreach (var w in wanted.Where(w => !existing.Any(e => $"{e.Module}.{e.Action}" == w))) { var p = w.Split('.'); db.RolePermissions.Add(new RolePermission { RoleId = id, Module = p[0], Action = p[1] }); }
        await db.SaveChangesAsync();
        foreach (var u in await users.GetUsersInRoleAsync(role.Name!)) await users.UpdateSecurityStampAsync(u); // force re-login so new claims apply
        TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Permissions), new { id });
    }

    [HasPermission(Modules.Admin, "View")]
    public async Task<IActionResult> Plans() => View((await db.SubscriptionPlans.AsNoTracking().ToListAsync()).OrderBy(p => p.PriceInr).ToList()); // client-side sort: SQLite cannot ORDER BY decimal

    /// <summary>For money received outside the app (cash, UPI). Recorded as a "manual" payment.</summary>
    [HttpPost, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> GrantPlan(Guid userId, Guid planId, [FromServices] KrushiMitra.Web.Services.VisitNotifier notify)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId); var plan = await db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == planId && p.IsActive); if (user == null || plan == null) return NotFound();
        var tenant = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == user.TenantId); if (tenant == null || tenant.Kind != plan.Audience) return BadRequest();
        var now = DateTime.UtcNow;
        var last = (await db.TenantSubscriptions.IgnoreQueryFilters().Where(s => s.TenantId == tenant.Id && s.PlanId == plan.Id && !s.IsDeleted).ToListAsync()).Select(s => (DateTime?)s.EndUtc).Max();
        var end = (last > now ? last.Value : now).AddDays(plan.BillingDays);
        db.TenantSubscriptions.Add(new TenantSubscription { TenantId = tenant.Id, PlanId = plan.Id, Status = SubscriptionStatus.Active, StartUtc = now, EndUtc = end });
        db.PaymentRecords.Add(new PaymentRecord { TenantId = tenant.Id, PlanId = plan.Id, Amount = plan.PriceInr, Status = PaymentStatus.Paid, Mode = "manual" });
        await db.SaveChangesAsync();
        await notify.NotifyAsync(tenant.Id, $"act:plan:{Guid.NewGuid():N}", "Push.PlanOn", $"{plan.Name} · {end:dd-MM-yyyy}");
        TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Users));
    }

    [HasPermission(Modules.Admin, "View")]
    public async Task<IActionResult> Audit() => View(await db.AuditLogs.AsNoTracking().OrderByDescending(a => a.CreatedAtUtc).PageAsync(HttpContext));

    // ---- verification (shops with licences, experts with qualifications) ----
    [HasPermission(Modules.Admin, "View")]
    public async Task<IActionResult> Verify()
    {
        ViewBag.Shops = await db.ShopProfiles.IgnoreQueryFilters().AsNoTracking().Where(s => !s.IsDeleted).OrderBy(s => s.IsVerified).ToListAsync();
        ViewBag.Experts = await db.ExpertProfiles.IgnoreQueryFilters().AsNoTracking().Where(s => !s.IsDeleted).OrderBy(s => s.IsVerified).ToListAsync();
        ViewBag.Vets = await db.VetProfiles.IgnoreQueryFilters().AsNoTracking().Where(s => !s.IsDeleted).OrderBy(s => s.IsVerified).ToListAsync();
        return View();
    }

    [HttpPost, HasPermission(Modules.Admin, "Approve")]
    public async Task<IActionResult> SetVerified(string kind, Guid id, bool verified, [FromServices] KrushiMitra.Web.Services.VisitNotifier notify)
    {
        KrushiMitra.Domain.Entities.VetProfile? approved = null;
        if (kind == "shop") { var s = await db.ShopProfiles.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id); if (s == null) return NotFound(); s.IsVerified = verified; }
        else if (kind == "expert") { var e = await db.ExpertProfiles.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id); if (e == null) return NotFound(); e.IsVerified = verified; }
        else if (kind == "vet") { var v = await db.VetProfiles.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id); if (v == null) return NotFound(); if (verified && !v.IsVerified) approved = v; v.IsVerified = verified; }
        else return BadRequest();
        await db.SaveChangesAsync();
        if (approved != null) await notify.NotifyAsync(approved.TenantId, $"act:vet:{Guid.NewGuid():N}", "Push.VetApproved", approved.Name);
        return RedirectToAction(nameof(Verify));
    }

    // ---- moderation ----
    [HasPermission(Modules.Admin, "View")]
    public async Task<IActionResult> Moderation()
    {
        ViewBag.Posts = await db.CommunityPosts.IgnoreQueryFilters().AsNoTracking().Where(p => !p.IsDeleted && (p.IsHidden || p.ReportCount > 0)).OrderByDescending(p => p.ReportCount).ToListAsync();
        ViewBag.Disputes = await db.MarketOrders.IgnoreQueryFilters().AsNoTracking().Where(o => !o.IsDeleted && o.Status == OrderStatus.Disputed).ToListAsync();
        ViewBag.Listings = await db.ProduceListings.IgnoreQueryFilters().AsNoTracking().Where(l => !l.IsDeleted && l.Status == ListingStatus.Active).OrderByDescending(l => l.CreatedAtUtc).Take(50).ToListAsync();
        return View();
    }

    [HttpPost, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> ModeratePost(Guid id, string act)
    {
        var p = await db.CommunityPosts.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id); if (p == null) return NotFound();
        if (act == "restore") { p.IsHidden = false; p.ReportCount = 0; } else if (act == "hide") p.IsHidden = true; else if (act == "delete") { p.IsDeleted = true; p.DeletedAtUtc = DateTime.UtcNow; } else return BadRequest();
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Moderation));
    }

    [HttpPost, HasPermission(Modules.Admin, "Manage")]
    public async Task<IActionResult> CloseListing(Guid id) { var l = await db.ProduceListings.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id); if (l == null) return NotFound(); l.Status = ListingStatus.Closed; await db.SaveChangesAsync(); return RedirectToAction(nameof(Moderation)); }

    // ---- support tickets ----
    [HasPermission(Modules2.Support, "Manage")] public async Task<IActionResult> Tickets() => View(await db.SupportTickets.IgnoreQueryFilters().AsNoTracking().Where(t => !t.IsDeleted).OrderBy(t => t.Status).ThenByDescending(t => t.CreatedAtUtc).PageAsync(HttpContext));
    [HttpPost, HasPermission(Modules2.Support, "Manage")]
    public async Task<IActionResult> ReplyTicket(Guid id, string reply, TicketStatus status, [FromServices] KrushiMitra.Web.Services.VisitNotifier notify)
    {
        var t = await db.SupportTickets.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id); if (t == null) return NotFound();
        t.Reply = (reply ?? "").Trim()[..Math.Min(2000, (reply ?? "").Trim().Length)]; t.Status = status;
        await db.SaveChangesAsync();
        await notify.NotifyAsync(t.TenantId, $"act:ticket:{Guid.NewGuid():N}", "Support reply", $"{t.Subject} — {L["Your ticket was updated."]}");
        return RedirectToAction(nameof(Tickets));
    }
}
