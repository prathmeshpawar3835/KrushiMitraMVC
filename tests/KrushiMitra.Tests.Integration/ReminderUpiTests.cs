using System.Net;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class ReminderUpiTests
{
    static async Task<T> Db<T>(AppFactory f, Func<AppDbContext, Task<T>> q) { using var s = f.Services.CreateScope(); return await q(s.ServiceProvider.GetRequiredService<AppDbContext>()); }
    static async Task<string> Page(HttpClient c, string url) => WebUtility.HtmlDecode(await c.GetStringAsync(url));
    static string Today => DateTime.Today.ToString("yyyy-MM-dd");

    static async Task<HttpResponseMessage> Bill(HttpClient vet, string phone, string village, string paid) => await Post(vet, "/VetWork/Create", new()
        { ["Date"] = Today, ["FarmerName"] = "Ganpat " + phone, ["FarmerPhone"] = phone, ["Village"] = village, ["Animal"] = "Cow", ["Disease"] = "ताप", ["VisitFee"] = "300", ["Paid"] = paid });

    static Task<HttpResponseMessage> Profile(HttpClient vet, string upi) => Post(vet, "/Vets/Profile", new()
        { ["Name"] = "डॉ. डेमो", ["Phone"] = "9000000007", ["Qualification"] = "BVSc", ["RegistrationNumber"] = "MH1", ["Village"] = "Sangola", ["Taluka"] = "Sangola", ["District"] = "Solapur", ["VisitFee"] = "300", ["UpiId"] = upi });

    [Fact] public async Task ABillWithMoneyDueShowsTheDoctorsUpiCode()
    {
        using var f = new AppFactory(); var vet = await Login(f, "vet");
        Assert.Contains("class=\"alert err pop\"", WebUtility.HtmlDecode(await (await Profile(vet, "not an id")).Content.ReadAsStringAsync()));
        Assert.Equal(HttpStatusCode.Redirect, (await Profile(vet, "doctor.demo@okbank")).StatusCode);
        var due = await Page(vet, (await Bill(vet, "9111111111", "Mahud", "100")).Headers.Location!.ToString());
        Assert.Contains("data:image/png;base64,", due); Assert.Contains("upi://pay?pa=doctor.demo@okbank", due); Assert.Contains("am=200.00", due);
        var paid = await Page(vet, (await Bill(vet, "9111111111", "Mahud", "300")).Headers.Location!.ToString());
        Assert.DoesNotContain("upi://", paid);
    }

    [Fact] public async Task AReminderReachesTheVillagesAppFarmersOnce()
    {
        using var f = new AppFactory(); var vet = await Login(f, "vet"); await Login(f, "farmer");
        await Bill(vet, "9000000001", "Mahud", "0");  // the demo farmer's number
        await Bill(vet, "9222222222", "Mahud", "0");  // no account
        await Bill(vet, "9333333333", "Javala", "0"); // another village
        await Db(f, async d => { foreach (var p in await d.VetProfiles.IgnoreQueryFilters().ToListAsync()) p.IsVerified = true; return await d.SaveChangesAsync(); });

        var page = await Page(vet, "/VetWork/Reminder?village=Mahud");
        Assert.Contains("या गावात 2 शेतकरी, त्यातले 1", page); Assert.DoesNotContain("9333333333", page);

        var form = new Dictionary<string, string> { ["village"] = "Mahud", ["vaccine"] = "लाळ खुरकूत", ["date"] = Today, ["message"] = "सकाळी ९" };
        for (var i = 0; i < 2; i++) Assert.Equal(HttpStatusCode.Redirect, (await Post(vet, "/VetWork/Reminder?village=Mahud", "/VetWork/Reminder", form)).StatusCode);
        var note = await Db(f, d => d.Notifications.IgnoreQueryFilters().SingleAsync(n => n.DedupeKey!.StartsWith("vacc:")));
        Assert.Contains("लाळ खुरकूत", note.Body); Assert.Contains("9000000007", note.Body);
        Assert.Contains("https://wa.me/919222222222?text=", await Page(vet, $"/VetWork/Reminder?village=Mahud&vaccine=FMD&date={Today}"));
    }
}
