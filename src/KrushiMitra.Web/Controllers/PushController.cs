using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Device = KrushiMitra.Domain.Entities.PushSubscription;

namespace KrushiMitra.Web.Controllers;

public record PushDevice(string Endpoint, string P256dh, string Auth);

[Authorize]
public class PushController(AppDbContext db, ICurrentUser me, UserManager<Domain.Entities.AppUser> users, VapidStore keys, IPushSender sender, IStringLocalizer<SharedResource> L) : Controller
{
    public static readonly string[] Groups = { "spray", "expense", "due", "weather", "scheme", "price" };
    static string Hash(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));

    [HttpGet, HasPermission(Modules2.Notifications, "View")]
    public async Task<IActionResult> Key() => Json(new { publicKey = (await keys.GetAsync()).PublicKey });

    [HttpPost, HasPermission(Modules2.Notifications, "Edit")]
    public async Task<IActionResult> Subscribe([FromBody] PushDevice d)
    {
        if (d == null || d.Endpoint is not { Length: > 0 and < 2000 } || !WebPushSender.IsPushService(d.Endpoint) || d.P256dh is not { Length: > 20 and < 200 } || d.Auth is not { Length: > 8 and < 100 }) return BadRequest();
        var hash = Hash(d.Endpoint);
        var muted = await db.PushSubscriptions.Where(x => x.UserId == me.UserId).Select(x => x.MutedGroups).FirstOrDefaultAsync() ?? "";
        // the same browser may have belonged to another account before: the row follows whoever switched it on now
        var row = await db.PushSubscriptions.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.EndpointHash == hash);
        if (row == null) db.PushSubscriptions.Add(row = new Device { EndpointHash = hash, SentUpToUtc = DateTime.UtcNow });
        else if (row.IsDeleted || row.UserId != me.UserId) row.SentUpToUtc = DateTime.UtcNow;
        row.IsDeleted = false; row.DeletedAtUtc = null; row.TenantId = me.TenantId; row.UserId = me.UserId!.Value;
        row.Endpoint = d.Endpoint; row.P256dh = d.P256dh; row.Auth = d.Auth; row.MutedGroups = muted;
        await db.SaveChangesAsync();
        // reminders are written in the language the farmer is using now
        var u = await users.FindByIdAsync(me.UserId.ToString()!); var lang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        if (u != null && u.Language != lang) { u.Language = lang; await users.UpdateAsync(u); }
        return Ok();
    }

    [HttpPost, HasPermission(Modules2.Notifications, "Edit")]
    public async Task<IActionResult> Unsubscribe([FromBody] PushDevice d)
    {
        var hash = Hash(d?.Endpoint ?? "");
        foreach (var x in await db.PushSubscriptions.Where(x => x.EndpointHash == hash && x.UserId == me.UserId).ToListAsync()) db.PushSubscriptions.Remove(x);
        await db.SaveChangesAsync(); return Ok();
    }

    [HttpPost, HasPermission(Modules2.Notifications, "Edit")]
    public async Task<IActionResult> Settings(string[] on)
    {
        var muted = string.Join(",", Groups.Except(on ?? Array.Empty<string>()));
        foreach (var x in await db.PushSubscriptions.Where(x => x.UserId == me.UserId).ToListAsync()) x.MutedGroups = muted;
        await db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return Redirect("/Notifications");
    }

    [HttpPost, HasPermission(Modules2.Notifications, "Edit")]
    public async Task<IActionResult> Test()
    {
        var sent = 0;
        foreach (var x in await db.PushSubscriptions.Where(x => x.UserId == me.UserId).ToListAsync())
            if (await sender.SendAsync(x, "KrushiMitra", L["Push.TestBody"].Value) == PushOutcome.Sent) sent++;
        return Json(new { message = sent > 0 ? L["Push.TestSent"].Value : L["Push.TestFailed"].Value });
    }
}
