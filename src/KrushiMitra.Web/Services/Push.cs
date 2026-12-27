using System.Security.Cryptography;
using System.Text.Json;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Device = KrushiMitra.Domain.Entities.PushSubscription;

namespace KrushiMitra.Web.Services;

public record VapidKeys(string PublicKey, string PrivateKey);
public enum PushOutcome { Sent, Gone, Failed }

/// <summary>The server's Web Push identity: from configuration (Push:PublicKey / Push:PrivateKey), otherwise generated once and kept in the database.</summary>
public class VapidStore(AppDbContext db, IConfiguration cfg)
{
    public async Task<VapidKeys> GetAsync(CancellationToken ct = default)
    {
        if (cfg["Push:PublicKey"] is { Length: > 0 } pub && cfg["Push:PrivateKey"] is { Length: > 0 } priv) return new(pub, priv);
        var saved = await db.AppSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == "PushVapid", ct);
        if (saved == null)
        {
            var k = Generate();
            db.AppSettings.Add(saved = new AppSetting { Key = "PushVapid", Value = k.PublicKey + "|" + k.PrivateKey });
            await db.SaveChangesAsync(ct);
        }
        var parts = saved.Value.Split('|'); return new(parts[0], parts[1]);
    }

    public static VapidKeys Generate()
    {
        using var ec = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var p = ec.ExportParameters(true);
        return new(WebEncoders.Base64UrlEncode(new byte[] { 4 }.Concat(p.Q.X!).Concat(p.Q.Y!).ToArray()), WebEncoders.Base64UrlEncode(p.D!));
    }
}

public interface IPushSender { Task<PushOutcome> SendAsync(Device device, string title, string body, CancellationToken ct = default); }

/// <summary>Sends through the browser maker's push service; the message is encrypted so only that device can read it.</summary>
public class WebPushSender(IHttpClientFactory http, VapidStore keys, IConfiguration cfg, ILogger<WebPushSender> log) : IPushSender
{
    /// <summary>The server posts to whatever address a browser registered, so only real push services are accepted.</summary>
    public static bool IsPushService(string endpoint) => Uri.TryCreate(endpoint, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps && u.IsDefaultPort &&
        (u.Host == "fcm.googleapis.com" || u.Host == "android.googleapis.com" || u.Host.EndsWith(".push.services.mozilla.com") || u.Host.EndsWith(".notify.windows.com") || u.Host.EndsWith(".push.apple.com"));

    public async Task<PushOutcome> SendAsync(Device device, string title, string body, CancellationToken ct = default)
    {
        if (!IsPushService(device.Endpoint)) return PushOutcome.Gone;
        try
        {
            var k = await keys.GetAsync(ct);
            var client = new PushServiceClient(http.CreateClient("push")) { DefaultAuthentication = new VapidAuthentication(k.PublicKey, k.PrivateKey) { Subject = cfg["Push:Subject"] ?? "mailto:admin@krushimitra.local" } };
            var target = new Lib.Net.Http.WebPush.PushSubscription { Endpoint = device.Endpoint };
            target.SetKey(PushEncryptionKeyName.P256DH, device.P256dh); target.SetKey(PushEncryptionKeyName.Auth, device.Auth);
            await client.RequestPushMessageDeliveryAsync(target, new PushMessage(JsonSerializer.Serialize(new { title, body, url = "/Notifications" })) { TimeToLive = 24 * 3600, Urgency = PushMessageUrgency.High }, ct);
            return PushOutcome.Sent;
        }
        catch (PushServiceClientException e) { log.LogWarning("Push refused: HTTP {Status}", (int)e.StatusCode); return (int)e.StatusCode is 404 or 410 ? PushOutcome.Gone : PushOutcome.Failed; }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or FormatException or ArgumentException or CryptographicException) { log.LogWarning("Push failed: {Type}", e.GetType().Name); return PushOutcome.Failed; }
    }
}

/// <summary>Sends each device the notifications it has not had yet.</summary>
public class PushDispatcher(AppDbContext db, IPushSender sender, IStringLocalizer<SharedResource> L)
{
    public static string Group(string? key) => key?.Split(':')[0] is "spray" or "wx" or "scheme" or "price" or "day" or "msg" ? key.Split(':')[0] switch { "wx" => "weather", "day" => "expense", var g => g } : "due";

    /// <summary>Keys written by VisitNotifier, which pushes immediately.</summary>
    public static bool SentAtOnce(string? key) => key?.Split(':')[0] is "visit" or "bill" or "signup" or "pay" or "vacc" or "act";

    public async Task RunAsync(DateTime indiaNow, CancellationToken ct = default)
    {
        if (indiaNow.Hour is < 6 or >= 22) return; // no night-time buzzing; it goes out in the morning
        foreach (var d in await db.PushSubscriptions.IgnoreQueryFilters().Where(d => !d.IsDeleted).ToListAsync(ct))
        {
            var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == d.UserId, ct);
            if (user == null || user.IsDeleted || user.LockoutEnd > DateTimeOffset.UtcNow) continue;
            var since = d.SentUpToUtc;
            var fresh = await db.Notifications.IgnoreQueryFilters().AsNoTracking()
                .Where(n => n.TenantId == d.TenantId && !n.IsDeleted && !n.IsRead && (n.UserId == null || n.UserId == d.UserId) && n.CreatedAtUtc > since)
                .OrderBy(n => n.CreatedAtUtc).ToListAsync(ct);
            if (fresh.Count == 0) continue;
            var muted = d.MutedGroups.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
            var wanted = fresh.Where(n => !SentAtOnce(n.DedupeKey) && !muted.Contains(Group(n.DedupeKey))).ToList();
            var outcome = PushOutcome.Sent;
            if (wanted.Count > 3) outcome = await sender.SendAsync(d, "KrushiMitra", string.Format(Text(user.Language), wanted.Count), ct);
            else foreach (var n in wanted) { outcome = await sender.SendAsync(d, n.Title, n.Body, ct); if (outcome != PushOutcome.Sent) break; }
            if (outcome == PushOutcome.Gone) db.PushSubscriptions.Remove(d);
            else if (outcome == PushOutcome.Sent) d.SentUpToUtc = fresh[^1].CreatedAtUtc;
            else continue; // temporary failure: try again next round
            await db.SaveChangesAsync(ct);
        }
    }

    string Text(string language)
    {
        var ui = System.Globalization.CultureInfo.CurrentUICulture;
        try { System.Globalization.CultureInfo.CurrentUICulture = new(language is "hi" ? "hi-IN" : language is "en" ? "en-IN" : "mr-IN"); return L["Push.Many"].Value; }
        finally { System.Globalization.CultureInfo.CurrentUICulture = ui; }
    }
}

/// <summary>Every few minutes: create due reminders for each farm, then push them. Works only while this server is running.</summary>
public class ReminderWorker(IServiceScopeFactory scopes, IConfiguration cfg, ILogger<ReminderWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        if (!cfg.GetValue("Push:WorkerEnabled", true)) return;
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(20), stop);
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(1, cfg.GetValue("Push:IntervalMinutes", 5))));
            var nextFeed = DateTime.UtcNow;
            do
            {
                if (cfg.GetValue("Schemes:AutoFetch", true) && DateTime.UtcNow >= nextFeed)
                {
                    nextFeed = DateTime.UtcNow.AddHours(2); // the feed only holds its latest twenty entries
                    try { using var s = scopes.CreateScope(); await s.ServiceProvider.GetRequiredService<SchemeFeedService>().FetchAsync(stop); }
                    catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "Scheme feed round failed"); }
                }
                try { await RunOnceAsync(IndiaTime.Now, stop); }
                catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "Reminder round failed"); }
            } while (await timer.WaitForNextTickAsync(stop));
        }
        catch (OperationCanceledException) { }
    }

    public async Task RunOnceAsync(DateTime indiaNow, CancellationToken ct = default)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var farms = await db.Tenants.IgnoreQueryFilters().AsNoTracking().Where(t => (t.Kind == TenantKind.Farmer || t.Kind == TenantKind.Vet || t.Kind == TenantKind.Dairy) && !t.IsDeleted).Select(t => t.Id).ToListAsync(ct);
        var withDevice = (await db.PushSubscriptions.IgnoreQueryFilters().Where(d => !d.IsDeleted).Select(d => d.TenantId).Distinct().ToListAsync(ct)).ToHashSet();
        foreach (var id in farms)
        {
            try
            {
                using var inner = scopes.CreateScope();
                var idb = inner.ServiceProvider.GetRequiredService<AppDbContext>();
                var owner = await idb.Users.AsNoTracking().Where(u => u.TenantId == id && !u.IsDeleted).OrderBy(u => u.Email).Select(u => new { u.Language, u.District }).FirstOrDefaultAsync(ct);
                if (!await inner.ServiceProvider.GetRequiredService<PlanService>().HasAccessAsync(id)) continue;
                if (owner != null) await inner.ServiceProvider.GetRequiredService<ReminderService>().GenerateAsync(id, owner.Language, owner.District, indiaNow, withDevice.Contains(id), ct);
            }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "Reminders failed for one farm"); }
        }
        await scope.ServiceProvider.GetRequiredService<PushDispatcher>().RunAsync(indiaNow, ct);
    }
}
