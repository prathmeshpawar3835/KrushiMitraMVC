using System.Net;
using System.Text.RegularExpressions;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class VetWorkTests
{
    static async Task<T> Db<T>(AppFactory f, Func<AppDbContext, Task<T>> q) { using var s = f.Services.CreateScope(); return await q(s.ServiceProvider.GetRequiredService<AppDbContext>()); }
    static string Today => DateTime.UtcNow.AddHours(5.5).ToString("yyyy-MM-dd");

    [Fact] public async Task PurchaseAddsStockAndBillUsesItAndTracksBalanceThenDeleteRestores()
    {
        using var f = new AppFactory(); var vet = await Login(f, "vet");
        Assert.Contains("Meloxicam", await vet.GetStringAsync("/VetWork/Purchases"));   // ready-made dropdown
        var all = await Db(f, d => d.VetMedicines.IgnoreQueryFilters().ToListAsync());
        Assert.Equal(KrushiMitra.Web.Services.VetCatalog.All.Length, all.Count); Assert.True(all.Count > 150);
        Assert.DoesNotContain(all, m => m.Name.Contains("Diclofenac") || m.Name.Contains("Nimesulide"));
        await vet.GetStringAsync("/VetWork/Medicines"); // opening again adds nothing twice
        Assert.Equal(all.Count, await Db(f, d => d.VetMedicines.IgnoreQueryFilters().CountAsync()));
        var med = await Db(f, d => d.VetMedicines.IgnoreQueryFilters().FirstAsync(m => m.Name == "Meloxicam" && m.Form == "Injection"));
        async Task<decimal> Stock() => (await Db(f, d => d.VetMedicines.IgnoreQueryFilters().FirstAsync(m => m.Id == med.Id))).Stock;

        await Post(vet, "/VetWork/Purchases", "/VetWork/Purchase", new() { ["Date"] = Today, ["MedicineId"] = med.Id.ToString(), ["Supplier"] = "ABC Medical", ["Quantity"] = "10", ["Rate"] = "40", ["Paid"] = "100", ["SellRate"] = "60", ["Form"] = "Injection" });
        Assert.Equal(10, await Stock());
        var r = await Post(vet, "/VetWork/Create", new() { ["Date"] = Today, ["FarmerName"] = "Ganpat", ["FarmerPhone"] = "9876543210", ["Animal"] = "Cow", ["Disease"] = "ताप", ["VisitFee"] = "200", ["Paid"] = "150", ["ToKhata"] = "true",
            ["Lines[0].MedicineId"] = med.Id.ToString(), ["Lines[0].Quantity"] = "2", ["Lines[0].Rate"] = "60" });
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        var bill = WebUtility.HtmlDecode(await vet.GetStringAsync(r.Headers.Location!.ToString()));
        Assert.Contains("₹320", bill); Assert.Contains("₹170", bill); Assert.Equal(8, await Stock());
        var khata = await vet.GetStringAsync("/Khata"); Assert.Contains("Ganpat", khata); Assert.Contains("ABC Medical", khata);
        Assert.Contains("170", khata); Assert.Contains("300", khata); // farmer owes 170; vet owes the supplier 300

        var id = r.Headers.Location!.ToString().Split('/').Last();
        await Post(vet, "/VetWork/Cases", "/VetWork/DeleteCase/" + id, new());
        Assert.Equal(10, await Stock());
        Assert.Equal(1, await Db(f, d => d.KhataEntries.IgnoreQueryFilters().CountAsync(e => !e.IsDeleted && e.ClientRequestId != null && e.ClientRequestId.StartsWith("vet"))));
        // farmers cannot reach the vet's books
        Assert.Contains("Denied", (await (await Login(f, "farmer")).GetAsync("/VetWork/Cases")).Headers.Location!.ToString());
    }

    [Fact] public async Task VisitRequestReachesVetAndAnswerReachesFarmer()
    {
        using var f = new AppFactory(); var farmer = await Login(f, "farmer"); var vet = await Login(f, "vet");
        var vetId = Regex.Match(await farmer.GetStringAsync("/Vets"), "/Visits/New/" + G).Groups[1].Value;
        var sent = await Post(farmer, $"/Visits/New/{vetId}", "/Visits/New", new() { ["VetId"] = vetId, ["Animal"] = "Buffalo", ["Problem"] = "चारा खात नाही", ["Phone"] = "9000000001", ["PreferredDate"] = Today });
        Assert.Equal("/Visits/Mine", sent.Headers.Location!.ToString());
        Assert.Contains("नवीन भेट विनंती", WebUtility.HtmlDecode(await vet.GetStringAsync("/Notifications")));
        var inbox = WebUtility.HtmlDecode(await vet.GetStringAsync("/Visits/Inbox")); Assert.Contains("चारा खात नाही", inbox);
        var visit = Regex.Match(inbox, "/Visits/Respond/" + G).Groups[1].Value;
        await Post(vet, "/Visits/Inbox", "/Visits/Respond/" + visit, new() { ["accept"] = "true", ["reply"] = "5 वाजता येतो" });
        var note = WebUtility.HtmlDecode(await farmer.GetStringAsync("/Notifications")); Assert.Contains("डॉक्टरांनी विनंती स्वीकारली", note); Assert.Contains("5 वाजता येतो", note);
        // the farmer cannot answer their own request
        var token = await Token(farmer, "/Visits/Mine");
        var forged = await farmer.PostAsync("/Visits/Respond/" + visit, new FormUrlEncodedContent(new Dictionary<string, string> { ["accept"] = "false", ["__RequestVerificationToken"] = token }));
        Assert.Contains("Denied", forged.Headers.Location!.ToString());
    }

    [Fact] public async Task TomorrowsVisitRemindsBothSidesAndVetGetsTheDaysTotal()
    {
        using var f = new AppFactory(); var farmer = await Login(f, "farmer"); var vet = await Login(f, "vet");
        var today = KrushiMitra.Web.Services.IndiaTime.Now.Date;
        var vetId = Regex.Match(await farmer.GetStringAsync("/Vets"), "/Visits/New/" + G).Groups[1].Value;
        await Post(farmer, $"/Visits/New/{vetId}", "/Visits/New", new() { ["VetId"] = vetId, ["Animal"] = "Cow", ["Problem"] = "ताप आहे", ["Phone"] = "9000000001", ["PreferredDate"] = today.AddDays(1).ToString("yyyy-MM-dd") });
        await Post(vet, "/VetWork/Create", new() { ["Date"] = today.ToString("yyyy-MM-dd"), ["FarmerName"] = "Ganpat", ["Animal"] = "Cow", ["Disease"] = "ताप", ["VisitFee"] = "500", ["Paid"] = "300" });

        var worker = f.Services.GetRequiredService<KrushiMitra.Web.Services.ReminderWorker>();
        await worker.RunOnceAsync(today.AddHours(20).AddMinutes(5));
        await worker.RunOnceAsync(today.AddHours(20).AddMinutes(10));

        var notes = await Db(f, d => d.Notifications.IgnoreQueryFilters().Where(n => n.DedupeKey!.StartsWith("visitday:") || n.DedupeKey.StartsWith("day:")).ToListAsync());
        var reminders = notes.Where(n => n.DedupeKey!.StartsWith("visitday:")).ToList();
        Assert.Equal(2, reminders.Count);                                   // one each, never twice
        Assert.Equal(2, reminders.Select(n => n.TenantId).Distinct().Count());
        Assert.Contains(reminders, n => n.Title == "उद्या डॉक्टरांची भेट आहे");
        Assert.Contains(reminders, n => n.Title == "उद्या भेट द्यायची आहे" && n.Body.Contains("ताप आहे") && n.Body.Contains("अजून स्वीकारलेली नाही"));
        var total = Assert.Single(notes, n => n.Title == "आजचे एकूण बिल");
        Assert.Contains("₹500", total.Body); Assert.Contains("₹300", total.Body); Assert.Contains("₹200", total.Body);
    }
}
