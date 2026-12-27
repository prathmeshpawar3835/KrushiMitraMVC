using System.Net;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class PhoneMatchTests
{
    [Fact] public async Task ABillIsFoundHoweverTheNumberWasTypedAndOnlyForThatNumber()
    {
        using var f = new AppFactory(); var vet = await Login(f, "vet"); var farmer = await Login(f, "farmer");
        using (var s = f.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            foreach (var p in await db.VetProfiles.IgnoreQueryFilters().ToListAsync()) p.IsVerified = true;
            await db.SaveChangesAsync();
        }
        async Task Bill(string phone, string disease) => await Post(vet, "/VetWork/Create", new() { ["Date"] = DateTime.Today.ToString("yyyy-MM-dd"), ["FarmerName"] = "G " + disease, ["FarmerPhone"] = phone, ["Animal"] = "Cow", ["Disease"] = disease, ["VisitFee"] = "300", ["Paid"] = "0", ["ToKhata"] = "true" });
        await Bill("+91 90000 00001", "spaced-number");
        await Bill("9100000000001", "other-number"); // the same digits are in here, but it is another number

        var list = await farmer.GetStringAsync("/DoctorAccounts");
        var id = System.Text.RegularExpressions.Regex.Match(list, "/DoctorAccounts/Vet/" + G).Groups[1].Value;
        var page = WebUtility.HtmlDecode(await farmer.GetStringAsync($"/DoctorAccounts/Vet/{id}"));
        Assert.Contains("spaced-number", page); Assert.DoesNotContain("other-number", page);
    }
}
