using KrushiMitra.Application.Abstractions;
using KrushiMitra.Application.Calculators;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

[Authorize]
public class WeatherController(AppDbContext db, WeatherService wx, PlanService plans, ICurrentUser me) : Controller
{
    [HasPermission(Modules2.Weather, "View")]
    public async Task<IActionResult> Index(Guid? farmId)
    {
        if (!await plans.HasFeatureAsync(me.TenantId, "Weather")) return RedirectToAction("Index", "Subscription");
        var farms = await db.Farms.AsNoTracking().Where(f => f.Latitude != null && f.Longitude != null).ToListAsync();
        ViewBag.AllFarms = await db.Farms.AsNoTracking().CountAsync();
        var farm = farms.FirstOrDefault(f => f.Id == farmId) ?? farms.FirstOrDefault(); ViewBag.Farms = farms; ViewBag.Farm = farm;
        if (farm != null) { var r = await wx.GetAsync(farm.Latitude!.Value, farm.Longitude!.Value, HttpContext.RequestAborted); ViewBag.Result = r; ViewBag.Advice = r.Ok ? WeatherAdvisor.Evaluate(r.Days) : new List<WeatherAdvice>(); }
        return View();
    }
}

[Authorize]
public class NotificationsController(AppDbContext db, ICurrentUser me, UserManagerAccessor users, IConfiguration cfg, ReminderService reminders) : Controller
{
    [HasPermission(Modules2.Notifications, "View")]
    public async Task<IActionResult> Index()
    {
        var user = await users.FindAsync(me.UserId);
        await reminders.GenerateAsync(me.TenantId, System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, user?.District, IndiaTime.Now, fetchOnline: false);
        var mine = await db.PushSubscriptions.AsNoTracking().Where(x => x.UserId == me.UserId).ToListAsync();
        ViewBag.Devices = mine.Count; ViewBag.Muted = (mine.FirstOrDefault()?.MutedGroups ?? "").Split(',');
        var list = await db.Notifications.AsNoTracking().Where(n => n.UserId == null || n.UserId == me.UserId).OrderByDescending(n => n.CreatedAtUtc).PageAsync(HttpContext);
        return View(list);
    }

    /// <summary>Polled by open pages so each new notification can be shown and heard.</summary>
    [HasPermission(Modules2.Notifications, "View"), ResponseCache(NoStore = true)]
    public async Task<IActionResult> Latest()
    {
        var unread = db.Notifications.AsNoTracking().Where(n => (n.UserId == null || n.UserId == me.UserId) && !n.IsRead);
        var rows = await unread.OrderByDescending(n => n.CreatedAtUtc).Take(10).ToListAsync();
        Response.Headers["X-Unread"] = (await unread.CountAsync()).ToString(); // the number on the bell
        return Json(rows.Select(n => new { n.Title, n.Body, at = new DateTimeOffset(DateTime.SpecifyKind(n.CreatedAtUtc, DateTimeKind.Utc)).ToUnixTimeMilliseconds() }));
    }

    [HttpPost, HasPermission(Modules2.Notifications, "Edit")]
    public async Task<IActionResult> MarkRead(Guid? id)
    {
        var q = db.Notifications.Where(n => (n.UserId == null || n.UserId == me.UserId) && !n.IsRead); if (id != null) q = q.Where(n => n.Id == id);
        foreach (var n in await q.ToListAsync()) n.IsRead = true; await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }

    // ---- SMS composer: opens the user's own SMS app. We can only record that the composer was opened / user says it was sent, never "delivered". ----
    int DailyLimit => cfg.GetValue("Sms:DailyLimit", 100);

    [HasPermission(Modules2.Notifications, "View")]
    public async Task<IActionResult> Sms()
    {
        var since = DateTime.UtcNow.Date; ViewBag.Today = await db.SmsRequests.CountAsync(s => s.CreatedAtUtc >= since); ViewBag.Limit = DailyLimit;
        ViewBag.Recent = (await db.SmsRequests.AsNoTracking().ToListAsync()).OrderByDescending(s => s.CreatedAtUtc).Take(15).ToList();
        ViewBag.OptIn = await users.SmsOptInAsync(me.UserId); return View();
    }

    [HttpPost, HasPermission(Modules2.Notifications, "Add")]
    public async Task<IActionResult> Sms(string to, string body)
    {
        to = new string((to ?? "").Where(c => char.IsDigit(c) || c == '+').ToArray()); body = (body ?? "").Trim();
        if (to.Length < 10 || to.Length > 15 || body.Length == 0 || body.Length > 480) { TempData["Err"] = "Enter a valid phone number and a message up to 480 characters."; return RedirectToAction(nameof(Sms)); }
        var since = DateTime.UtcNow.Date; if (await db.SmsRequests.CountAsync(s => s.CreatedAtUtc >= since) >= DailyLimit) { TempData["Err"] = "Daily SMS limit reached."; return RedirectToAction(nameof(Sms)); }
        if (!await users.SmsOptInAsync(me.UserId)) { TempData["Err"] = "Please confirm SMS consent first."; return RedirectToAction(nameof(Sms)); }
        var r = new SmsRequest { ToNumber = to, Body = body, Status = SmsStatus.ComposerOpened }; db.SmsRequests.Add(r); await db.SaveChangesAsync();
        TempData["SmsLink"] = "sms:" + to + "?body=" + Uri.EscapeDataString(body); TempData["SmsId"] = r.Id.ToString(); return RedirectToAction(nameof(Sms)); // the user taps the link; their own device sends it
    }

    [HttpPost, HasPermission(Modules2.Notifications, "Edit")]
    public async Task<IActionResult> SmsSent(Guid id) { var s = await db.SmsRequests.FirstOrDefaultAsync(x => x.Id == id); if (s == null) return NotFound(); s.Status = SmsStatus.UserReportedSent; await db.SaveChangesAsync(); return RedirectToAction(nameof(Sms)); }

    [HttpPost, HasPermission(Modules2.Notifications, "Edit")]
    public async Task<IActionResult> SmsConsent(bool optIn) { await users.SetSmsOptInAsync(me.UserId, optIn); return RedirectToAction(nameof(Sms)); }
}

public class UserManagerAccessor(Microsoft.AspNetCore.Identity.UserManager<AppUser> um)
{
    public async Task<AppUser?> FindAsync(Guid? id) => id == null ? null : await um.FindByIdAsync(id.Value.ToString());
    public async Task<bool> SmsOptInAsync(Guid? id) => id != null && (await um.FindByIdAsync(id.Value.ToString()))?.SmsOptIn == true;
    public async Task SetSmsOptInAsync(Guid? id, bool v) { if (id == null) return; var u = await um.FindByIdAsync(id.Value.ToString()); if (u != null) { u.SmsOptIn = v; await um.UpdateAsync(u); } }
}

[Authorize]
public class MarketController(AppDbContext db, MarketDataService mkt, PlanService plans, ICurrentUser me) : Controller
{
    [HasPermission(Modules.Sales, "View")]
    public async Task<IActionResult> Index(string? commodity, string? state)
    {
        if (!await plans.HasFeatureAsync(me.TenantId, "Market")) return RedirectToAction("Index", "Subscription");
        ViewBag.Result = await mkt.GetAsync(commodity, state, HttpContext.RequestAborted); ViewBag.Commodity = commodity; ViewBag.State = state;
        var res = (MarketResult)ViewBag.Result; var alerts = (await db.TargetAlerts.AsNoTracking().ToListAsync()).OrderBy(a => a.Commodity).ToList();
        ViewBag.Alerts = alerts; return View();
    }

    [HttpPost, HasPermission(Modules.Sales, "Add")]
    public async Task<IActionResult> AddAlert(string commodity, decimal targetPrice, bool above = true)
    {
        if (string.IsNullOrWhiteSpace(commodity) || commodity.Length > 60 || targetPrice <= 0 || targetPrice > 10_000_000) { TempData["Err"] = "Enter a commodity and a positive price."; return RedirectToAction(nameof(Index)); }
        db.TargetAlerts.Add(new TargetAlert { Commodity = commodity.Trim(), TargetPrice = targetPrice, Above = above }); await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }

    [HttpPost, HasPermission(Modules.Sales, "Delete")]
    public async Task<IActionResult> DeleteAlert(Guid id) { var a = await db.TargetAlerts.FirstOrDefaultAsync(x => x.Id == id); if (a == null) return NotFound(); db.TargetAlerts.Remove(a); await db.SaveChangesAsync(); return RedirectToAction(nameof(Index)); }
}
