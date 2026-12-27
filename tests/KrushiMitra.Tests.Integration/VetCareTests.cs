using System.Net;
using System.Text.RegularExpressions;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class VetCareTests
{
    static async Task<T> Db<T>(AppFactory f, Func<AppDbContext, Task<T>> q) { using var s = f.Services.CreateScope(); return await q(s.ServiceProvider.GetRequiredService<AppDbContext>()); }
    static string Day(int add) => IndiaTime.Now.Date.AddDays(add).ToString("yyyy-MM-dd");
    static async Task<string> Page(HttpClient c, string url) => WebUtility.HtmlDecode(await c.GetStringAsync(url));

    static async Task<string> Request(HttpClient farmer, byte[] photo, string fileName)
    {
        var vetId = Regex.Match(await farmer.GetStringAsync("/Vets"), "/Visits/New/" + G).Groups[1].Value;
        var form = new MultipartFormDataContent {
            { new StringContent(vetId), "VetId" }, { new StringContent("Cow"), "Animal" }, { new StringContent("लंगडते आहे"), "Problem" }, { new StringContent("9000000001"), "Phone" }, { new StringContent(Day(3)), "PreferredDate" },
            { new ByteArrayContent(photo), "Photo", fileName }, { new StringContent(await Token(farmer, $"/Visits/New/{vetId}")), "__RequestVerificationToken" } };
        var r = await farmer.PostAsync("/Visits/New", form);
        return r.StatusCode == HttpStatusCode.Redirect ? "sent" : WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());
    }

    [Fact] public async Task PhotoIsSniffedAndOnlyTheTwoSidesCanSeeIt()
    {
        using var f = new AppFactory(); var farmer = await Login(f, "farmer"); var vet = await Login(f, "vet");
        Assert.Contains("४ एमबी", await Request(farmer, "<script>x</script>"u8.ToArray(), "cow.jpg"));
        Assert.Equal("sent", await Request(farmer, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3 }, "cow.jpg"));
        var url = Regex.Match(await Page(vet, "/Visits/Inbox"), "/Visits/Photo/" + G).Value;
        Assert.Equal("image/jpeg", (await vet.GetAsync(url)).Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.OK, (await farmer.GetAsync(url)).StatusCode);
        var other = await Login(f, "shop");
        Assert.NotEqual(HttpStatusCode.OK, (await other.GetAsync(url)).StatusCode);
    }

    [Fact] public async Task FollowUpInseminationStockExpiryDuesAndReport()
    {
        using var f = new AppFactory(); var farmer = await Login(f, "farmer"); var vet = await Login(f, "vet");
        Assert.Equal("sent", await Request(farmer, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, "a.jpg")); // links this farmer's phone to the vet

        await Post(vet, "/VetWork/Create", new() { ["Date"] = Day(0), ["FarmerName"] = "Ganpat", ["FarmerPhone"] = "9000000001", ["Animal"] = "Cow", ["AnimalTag"] = "TAG7", ["Disease"] = "ताप", ["VisitFee"] = "500", ["Paid"] = "100", ["ToKhata"] = "true", ["NextDate"] = Day(1), ["NextPurpose"] = "दुसरा डोस" });
        await Post(vet, "/VetWork/Create", new() { ["Date"] = Day(0), ["FarmerName"] = "Stranger", ["FarmerPhone"] = "9111111111", ["Animal"] = "Goat", ["Disease"] = "ताप", ["VisitFee"] = "100", ["Paid"] = "100", ["NextDate"] = Day(1) });
        var follow = await Db(f, d => d.VetFollowUps.IgnoreQueryFilters().ToListAsync());
        Assert.NotNull(follow.Single(x => x.FarmerName == "Ganpat").FarmerTenantId);
        Assert.Null(follow.Single(x => x.FarmerName == "Stranger").FarmerTenantId); // unknown number: nobody is messaged

        await Post(vet, "/VetCare/Inseminations", "/VetCare/Inseminate", new() { ["Date"] = Day(-85), ["FarmerName"] = "Ganpat", ["FarmerPhone"] = "9000000001", ["Animal"] = "Buffalo", ["SemenNo"] = "B-12" });
        var ai = await Db(f, d => d.VetInseminations.IgnoreQueryFilters().SingleAsync());
        Assert.Equal(ai.Date.AddDays(310), ai.ExpectedCalving);

        var med = await Db(f, async d => { await vet.GetStringAsync("/VetWork/Medicines"); return await d.VetMedicines.IgnoreQueryFilters().FirstAsync(m => m.Name == "Meloxicam" && m.Form == "Injection"); });
        await Post(vet, "/VetWork/Medicines", "/VetWork/AddMedicine", new() { ["name"] = "Meloxicam", ["form"] = "Injection", ["sellRate"] = "0", ["minStock"] = "20" });
        await Post(vet, "/VetWork/Purchases", "/VetWork/Purchase", new() { ["Date"] = Day(0), ["MedicineId"] = med.Id.ToString(), ["Supplier"] = "ABC", ["Quantity"] = "5", ["Rate"] = "10", ["Paid"] = "50", ["Form"] = "Injection", ["ExpiryDate"] = Day(10) });

        var worker = f.Services.GetRequiredService<ReminderWorker>(); var at = IndiaTime.Now.Date.AddHours(17).AddMinutes(5);
        await worker.RunOnceAsync(at); await worker.RunOnceAsync(at.AddMinutes(5));
        var notes = await Db(f, d => d.Notifications.IgnoreQueryFilters().Where(n => n.DedupeKey != null).ToListAsync());
        int Count(string prefix) => notes.Count(n => n.DedupeKey!.StartsWith(prefix));
        Assert.Equal(3, Count("follow:"));  // vet: two, farmer: only their own
        Assert.Equal(2, Count("ai:"));      // pregnancy check, both sides
        Assert.Equal(1, Count("stock:")); Assert.Equal(1, Count("expiry:"));

        var history = await Page(vet, "/VetCare/History?q=TAG7"); Assert.Contains("Ganpat", history); Assert.DoesNotContain("Stranger", history);
        var dues = await Page(vet, "/VetCare/Dues"); Assert.Contains("Ganpat", dues); Assert.Contains("₹400", dues);
        var report = await Page(vet, "/VetCare/Report"); Assert.Contains("₹600", report); Assert.Contains("ताप", report);
        var csv = await vet.GetStringAsync("/VetCare/ReportCsv"); Assert.Contains("\"Ganpat\"", csv);
        foreach (var url in new[] { "/VetCare/FollowUps", "/VetCare/Inseminations", "/VetWork/Medicines", "/VetWork/Create" }) Assert.Equal(HttpStatusCode.OK, (await vet.GetAsync(url)).StatusCode);
        foreach (var url in new[] { "/VetCare/FollowUps", "/VetCare/Dues", "/VetCare/Report", "/VetCare/History?q=a" })
            Assert.Contains("Denied", (await farmer.GetAsync(url)).Headers.Location!.ToString());
    }

    [Fact] public async Task FarmerCannotReportPaymentAndAnEarlierReportStillCountsOnlyAfterConfirmation()
    {
        using var f = new AppFactory(); var farmer = await Login(f, "farmer"); var vet = await Login(f, "vet");
        Assert.Equal("sent", await Request(farmer, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, "a.jpg"));
        var visit = await Db(f, d => d.VetVisits.IgnoreQueryFilters().SingleAsync());
        await Post(vet, "/VetWork/Create", new() { ["Date"] = Day(0), ["FarmerName"] = "Ganpat", ["FarmerPhone"] = "9000000001", ["Animal"] = "Cow", ["Disease"] = "ताप", ["VisitFee"] = "500", ["Paid"] = "100", ["ToKhata"] = "true", ["VisitId"] = visit.Id.ToString() });
        var vetId = visit.VetTenantId;
        var refused = await Post(farmer, $"/DoctorAccounts/Vet/{vetId}", $"/DoctorAccounts/Pay/{vetId}", new() { ["amount"] = "250", ["mode"] = "Upi", ["date"] = Day(0) });
        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
        // reported before doctors alone wrote the account
        var pay = new KrushiMitra.Domain.Entities.VetPayment { TenantId = visit.TenantId, VetTenantId = vetId, FarmerName = "Ganpat", Amount = 250, Date = DateTime.Today, Mode = "Upi" };
        await Db(f, async d => { d.VetPayments.Add(pay); return await d.SaveChangesAsync(); });

        Assert.Contains("₹250", await Page(vet, "/VetCare/Receipts"));
        Assert.Contains("₹250", await Page(vet, $"/DoctorAccounts/Receipt/{pay.Id}"));
        Assert.Contains("₹400", await Page(farmer, $"/DoctorAccounts/Vet/{vetId}")); // not confirmed yet
        var other = await Login(f, "shop");
        Assert.NotEqual(HttpStatusCode.OK, (await other.GetAsync($"/DoctorAccounts/Receipt/{pay.Id}")).StatusCode);

        await Post(vet, "/VetCare/Receipts", $"/VetCare/Confirm/{pay.Id}", new() { ["received"] = "true" });
        Assert.Contains("₹150", await Page(farmer, $"/DoctorAccounts/Vet/{vetId}")); // counted once
        Assert.Contains("₹150", await Page(vet, "/VetCare/Dues"));
        var again = await Post(vet, "/VetCare/Receipts", $"/VetCare/Confirm/{pay.Id}", new() { ["received"] = "true" });
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact] public async Task BillTakesSeveralOptionalPhotosThatTheFarmerCanSee()
    {
        using var f = new AppFactory(); var farmer = await Login(f, "farmer"); var vet = await Login(f, "vet");
        var jpg = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 9 };
        Assert.Equal("sent", await Request(farmer, jpg, "a.jpg"));
        var visit = await Db(f, d => d.VetVisits.IgnoreQueryFilters().SingleAsync());
        var form = new MultipartFormDataContent { { new StringContent(Day(0)), "Date" }, { new StringContent("Ganpat"), "FarmerName" }, { new StringContent("Cow"), "Animal" }, { new StringContent("ताप"), "Disease" },
            { new StringContent("100"), "VisitFee" }, { new StringContent("0"), "Paid" }, { new StringContent(visit.Id.ToString()), "VisitId" },
            { new ByteArrayContent(jpg), "Photo", "1.jpg" }, { new ByteArrayContent(jpg), "Photo", "2.jpg" }, { new StringContent(await Token(vet, "/VetWork/Create")), "__RequestVerificationToken" } };
        Assert.Equal(HttpStatusCode.Redirect, (await vet.PostAsync("/VetWork/Create", form)).StatusCode);
        var bill = await Db(f, d => d.VetCases.IgnoreQueryFilters().SingleAsync());
        Assert.Equal(HttpStatusCode.OK, (await farmer.GetAsync($"/Visits/Photo/{bill.Id}?n=1")).StatusCode);
        Assert.Contains($"/Visits/Photo/{bill.Id}?n=1", await Page(farmer, $"/DoctorAccounts/Vet/{visit.VetTenantId}"));
        var other = await Login(f, "shop");
        Assert.NotEqual(HttpStatusCode.OK, (await other.GetAsync($"/Visits/Photo/{bill.Id}")).StatusCode);
    }
}
