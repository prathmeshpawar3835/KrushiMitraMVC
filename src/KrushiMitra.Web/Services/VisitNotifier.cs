using System.Globalization;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace KrushiMitra.Web.Services;

/// <summary>Tells the other side of a visit request at once: an in-app notification plus a push to their phones, day or night,
/// in the recipient's language. Returns how many devices the push service accepted.</summary>
public class VisitNotifier(AppDbContext db, IPushSender sender, IStringLocalizer<SharedResource> L)
{
    public async Task<int> NotifyAsync(Guid tenantId, string key, string titleKey, string body)
    {
        var language = await db.Users.AsNoTracking().Where(u => u.TenantId == tenantId && !u.IsDeleted).Select(u => u.Language).FirstOrDefaultAsync() ?? "mr";
        var previous = CultureInfo.CurrentUICulture; string title;
        try { CultureInfo.CurrentUICulture = new CultureInfo(language is "hi" ? "hi-IN" : language is "en" ? "en-IN" : "mr-IN"); title = L[titleKey].Value; }
        finally { CultureInfo.CurrentUICulture = previous; }
        db.Notifications.Add(new Notification { TenantId = tenantId, Title = title, Body = body, Kind = "warning", DedupeKey = key });
        await db.SaveChangesAsync();
        var sent = 0;
        foreach (var d in await db.PushSubscriptions.IgnoreQueryFilters().AsNoTracking().Where(d => d.TenantId == tenantId && !d.IsDeleted).ToListAsync())
            if (await sender.SendAsync(d, title, body) == PushOutcome.Sent) sent++;
        return sent;
    }
}
