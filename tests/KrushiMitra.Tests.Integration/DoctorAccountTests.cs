using System.Net;
using System.Text.RegularExpressions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class DoctorAccountTests
{
    static async Task<string> Page(HttpClient c, string url) => WebUtility.HtmlDecode(await c.GetStringAsync(url));
    static string Today => IndiaTime.Now.ToString("yyyy-MM-dd");

    static async Task SetFarmerPhone(AppFactory f, string phone)
    {
        using var s = f.Services.CreateScope(); var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Users.FirstAsync(u => u.Email == "farmer@demo.krushimitra.local")).PhoneNumber = phone; await db.SaveChangesAsync();
    }

    [Fact] public async Task FarmerSeesRegisteredVetsBillsAndLaterPaymentsButNobodyElses()
    {
        using var f = new AppFactory(); var farmer = await Login(f, "farmer"); await SetFarmerPhone(f, "9000000001"); var vet = await Login(f, "vet");
        await Post(vet, "/VetWork/Create", new() { ["Date"] = Today, ["FarmerName"] = "Ganpat", ["FarmerPhone"] = "+91 9000000001", ["Animal"] = "Cow", ["Disease"] = "कासदाह", ["VisitFee"] = "500", ["Paid"] = "100", ["ToKhata"] = "true" });
        await Post(vet, "/VetWork/Create", new() { ["Date"] = Today, ["FarmerName"] = "Other", ["FarmerPhone"] = "9111111111", ["Animal"] = "Cow", ["Disease"] = "पोटफुगी", ["VisitFee"] = "900", ["Paid"] = "0", ["ToKhata"] = "true" });

        var index = await Page(farmer, "/DoctorAccounts");
        var url = Regex.Match(index, "/DoctorAccounts/Vet/" + G).Value;
        var page = await Page(farmer, url);
        Assert.Contains("कासदाह", page); Assert.Contains("₹500", page); Assert.Contains("₹400", page); Assert.DoesNotContain("पोटफुगी", page);
        Assert.Contains("डॉक्टरांचं नवीन बिल", await Page(farmer, "/Notifications"));

        // money the vet takes later is visible to the farmer
        var party = Regex.Match(await Page(vet, "/VetCare/Dues"), @"Ganpat[\s\S]*?/Khata/Party/" + G).Groups[1].Value;
        await Post(vet, $"/Khata/Party/{party}", "/Khata/AddEntry", new() { ["partyId"] = party, ["gave"] = "false", ["amount"] = "150", ["date"] = Today });
        page = await Page(farmer, url); Assert.Contains("₹250", page);
        var told = await Page(farmer, "/Notifications");
        Assert.Contains("तुमचे पैसे मिळाल्याची नोंद", told); Assert.Contains("₹250", told);

        // the farmer only reads a registered doctor's account: no doctor of that number or name can be written by hand
        foreach (var (name, phone) in new[] { ("Any", "9000000007"), ("डॉ. डेमो पशुवैद्य", "") })
            await Post(farmer, "/DoctorAccounts", "/DoctorAccounts/AddDoctor", new() { ["name"] = name, ["phone"] = phone });
        Assert.DoesNotContain("/DoctorAccounts/Own/", await Page(farmer, "/DoctorAccounts"));

        Assert.Equal(HttpStatusCode.NotFound, (await farmer.GetAsync("/DoctorAccounts/Vet/" + Guid.NewGuid())).StatusCode);
    }

    [Fact] public async Task SharedNumberShowsNothingAndOwnDoctorAccountAddsUp()
    {
        using var f = new AppFactory(); var farmer = await Login(f, "farmer"); await SetFarmerPhone(f, "9000000002");
        using (var s = f.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            var me = await db.Users.FirstAsync(u => u.Email == "farmer@demo.krushimitra.local");
            var tenant = new KrushiMitra.Domain.Entities.Tenant { Name = "Second farm", Kind = TenantKind.Farmer }; db.Tenants.Add(tenant);
            db.Users.Add(new KrushiMitra.Domain.Entities.AppUser { UserName = "x@x.test", NormalizedUserName = "X@X.TEST", Email = "x@x.test", FullName = "X", TenantId = tenant.Id, PhoneNumber = me.PhoneNumber });
            await db.SaveChangesAsync();
        }
        var vet = await Login(f, "vet");
        await Post(vet, "/VetWork/Create", new() { ["Date"] = Today, ["FarmerName"] = "Ganpat", ["FarmerPhone"] = "9000000002", ["Animal"] = "Cow", ["Disease"] = "ताप", ["VisitFee"] = "500", ["Paid"] = "0" });
        Assert.DoesNotContain("/DoctorAccounts/Vet/", await Page(farmer, "/DoctorAccounts"));

        var added = await Post(farmer, "/DoctorAccounts", "/DoctorAccounts/AddDoctor", new() { ["name"] = "डॉ. पाटील", ["phone"] = "9222222222" });
        var own = added.Headers.Location!.ToString(); var id = own.Split('/').Last();
        await Post(farmer, own, "/DoctorAccounts/Add", new() { ["id"] = id, ["bill"] = "800", ["paid"] = "300", ["note"] = "गाय तपासणी", ["date"] = Today });
        var page = await Page(farmer, own); Assert.Contains("₹800", page); Assert.Contains("₹300", page); Assert.Contains("₹500", page); Assert.Contains("गाय तपासणी", page);
    }
}
