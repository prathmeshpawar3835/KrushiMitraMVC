using System.Net;
using System.Net.Http.Json;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class PushTests
{
    sealed class FakeSender : IPushSender
    {
        public readonly List<(string Title, string Body)> Sent = new(); public PushOutcome Result = PushOutcome.Sent;
        public Task<PushOutcome> SendAsync(KrushiMitra.Domain.Entities.PushSubscription d, string title, string body, CancellationToken ct = default) { if (Result == PushOutcome.Sent) Sent.Add((title, body)); return Task.FromResult(Result); }
    }

    static object Device(string endpoint) => new { endpoint, p256dh = new string('p', 87), auth = new string('a', 22) };

    static async Task<HttpResponseMessage> PostJson(HttpClient c, string url, object body)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        req.Headers.Add("RequestVerificationToken", await Token(c, "/Notifications"));
        return await c.SendAsync(req);
    }

    [Fact] public async Task RemindersReachSubscribedDeviceOnceAndRespectQuietHoursAndMutedGroups()
    {
        using var f = new AppFactory(); var fake = new FakeSender();
        using var g = f.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddScoped<IPushSender>(_ => fake)));
        var c = g.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await Post(c, "/Account/Login", new() { ["Email"] = "farmer@demo.krushimitra.local", ["Password"] = "Demo@12345" });
        var key = await c.GetStringAsync("/Push/Key"); Assert.Contains("publicKey", key); Assert.Equal(key, await c.GetStringAsync("/Push/Key")); // generated once, then stable

        Assert.Equal(HttpStatusCode.BadRequest, (await PostJson(c, "/Push/Subscribe", Device("https://evil.example/x"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostJson(c, "/Push/Subscribe", Device("https://fcm.googleapis.com/fcm/send/abc"))).StatusCode);

        var today = IndiaTime.Now.Date;
        using (var scope = g.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.FirstAsync(u => u.Email == "farmer@demo.krushimitra.local");
            var crop = await db.Crops.IgnoreQueryFilters().FirstAsync(x => x.TenantId == user.TenantId);
            db.SprayRecords.Add(new SprayRecord { TenantId = user.TenantId, CropId = crop.Id, SprayDate = today.AddDays(-10), NextSprayDate = today.AddDays(1) });
            db.FinanceTransactions.Add(new FinanceTransaction { TenantId = user.TenantId, Type = TransactionType.Expense, Date = today, Amount = 1234, PaidAmount = 1234, Category = ExpenseCategory.Diesel });
            await db.SaveChangesAsync();
        }
        var worker = g.Services.GetRequiredService<ReminderWorker>();
        await worker.RunOnceAsync(today.AddHours(23)); Assert.Empty(fake.Sent);            // night: nothing buzzes
        await worker.RunOnceAsync(today.AddHours(20).AddMinutes(5));
        Assert.Contains(fake.Sent, x => x.Title.Contains("आज") || x.Body.Contains("आठवणी"));
        var count = fake.Sent.Count; await worker.RunOnceAsync(today.AddHours(20).AddMinutes(10)); Assert.Equal(count, fake.Sent.Count); // never twice

        var page = System.Net.WebUtility.HtmlDecode(await c.GetStringAsync("/Notifications"));
        Assert.Contains("उद्या फवारणी आहे", page); Assert.Contains("आजचा एकूण खर्च", page);

        // switched-off group is not pushed; a dead device is forgotten
        await Post(c, "/Notifications", "/Push/Settings", new() { ["on"] = "due" });
        using (var scope = g.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); var d = await db.PushSubscriptions.IgnoreQueryFilters().SingleAsync();
            Assert.DoesNotContain("due", d.MutedGroups); Assert.Contains("scheme", d.MutedGroups);
            db.GovSchemes.Add(new GovScheme { Name = "Muted scheme", OfficialUrl = "https://example.org" }); await db.SaveChangesAsync();
        }
        await worker.RunOnceAsync(today.AddHours(21)); Assert.Equal(count, fake.Sent.Count);
        fake.Result = PushOutcome.Gone;
        using (var scope = g.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); var d = await db.PushSubscriptions.IgnoreQueryFilters().SingleAsync();
            db.Notifications.Add(new Notification { TenantId = d.TenantId, Title = "x", DedupeKey = "low:test" }); await db.SaveChangesAsync();
        }
        await worker.RunOnceAsync(today.AddHours(21));
        using (var scope = g.Services.CreateScope()) Assert.False(await scope.ServiceProvider.GetRequiredService<AppDbContext>().PushSubscriptions.AnyAsync(x => !x.IsDeleted && x.TenantId != Guid.Empty));
    }

    [Theory]
    [InlineData("https://fcm.googleapis.com/fcm/send/x", true)]
    [InlineData("https://updates.push.services.mozilla.com/wpush/v2/x", true)]
    [InlineData("http://fcm.googleapis.com/x", false)]
    [InlineData("https://localhost/x", false)]
    [InlineData("https://fcm.googleapis.com.evil.example/x", false)]
    public void OnlyRealPushServicesAreAccepted(string url, bool ok) => Assert.Equal(ok, WebPushSender.IsPushService(url));

    [Fact] public async Task RealSenderEncryptsAndPostsToThePushService()
    {
        // a real receiver key pair, so the library's encryption runs end to end; only the network is replaced
        var receiver = VapidStore.Generate(); var auth = "tBHItJI5svbpez7KI4CCXg";
        var seen = new List<HttpRequestMessage>();
        using var f = new AppFactory();
        using var g = f.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddHttpClient("push").ConfigurePrimaryHttpMessageHandler(() => new Stub(seen))));
        using var scope = g.Services.CreateScope();
        var outcome = await scope.ServiceProvider.GetRequiredService<IPushSender>().SendAsync(new() { Endpoint = "https://fcm.googleapis.com/fcm/send/abc", P256dh = receiver.PublicKey, Auth = auth }, "t", "secret text");
        Assert.Equal(PushOutcome.Sent, outcome); var r = Assert.Single(seen);
        Assert.Contains("aes128gcm", r.Content!.Headers.ContentEncoding); Assert.NotNull(r.Headers.Authorization);
    }

    sealed class Stub(List<HttpRequestMessage> seen) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) { seen.Add(r); return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created)); }
    }
}
