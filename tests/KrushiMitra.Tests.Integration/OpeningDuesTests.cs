using System.Net;
using System.Text.RegularExpressions;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class OpeningDuesTests
{
    static async Task<string> Page(HttpClient c, string url) => WebUtility.HtmlDecode(await c.GetStringAsync(url));

    [Fact] public void SheetWrittenIsReadBackAndCsvIsUnderstood()
    {
        var back = DuesSheet.Read(new MemoryStream(DuesSheet.Write(new[] { new[] { "नाव", "रक्कम" }, new[] { "रमेश, पाटील", "2500" } })), "a.xlsx")!;
        Assert.Equal("रमेश, पाटील", back[1][0]); Assert.Equal("2500", back[1][1]);
        var csv = DuesSheet.Read(new MemoryStream(System.Text.Encoding.UTF8.GetBytes("name,amount\r\n\"A, \"\"B\"\"\",10\r\n\r\n")), "a.csv")!;
        Assert.Equal(2, csv.Count); Assert.Equal("A, \"B\"", csv[1][0]);
        Assert.Null(DuesSheet.Read(new MemoryStream(new byte[] { 1, 2, 3 }), "a.xlsx"));
        Assert.Null(DuesSheet.Read(new MemoryStream(new byte[] { 0xC0, 0xC1 }), "a.csv"));
    }

    static async Task<HttpResponseMessage> Upload(HttpClient c, params string[][] rows)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(await Token(c, "/OpeningDues")), "__RequestVerificationToken" },
            { new ByteArrayContent(DuesSheet.Write(rows.Prepend(new[] { "नाव", "रक्कम", "मोबाईल", "गाव", "वस्ती" }))), "file", "old.xlsx" }
        };
        return await c.PostAsync("/OpeningDues/Upload", form);
    }

    /// <summary>The check screen's own hidden and typed values, as a browser would send them.</summary>
    static Dictionary<string, string> Fields(string html)
    {
        var f = new Dictionary<string, string>(); var index = 0;
        foreach (Match m in Regex.Matches(html, "<input[^>]*name=\"(batch|date|rows[^\"]*)\"[^>]*?value=\"([^\"]*)\""))
        {
            var name = m.Groups[1].Value;
            f[name == "rows.Index" ? $"rows.Index[{index++}]" : name] = WebUtility.HtmlDecode(m.Groups[2].Value);
        }
        return f;
    }

    static async Task<HttpResponseMessage> Save(HttpClient c, Dictionary<string, string> fields)
    {
        var pairs = fields.Select(p => new KeyValuePair<string, string>(p.Key.StartsWith("rows.Index[") ? "rows.Index" : p.Key, p.Value)).ToList();
        pairs.Add(new("__RequestVerificationToken", await Token(c, "/OpeningDues")));
        return await c.PostAsync("/OpeningDues/Save", new FormUrlEncodedContent(pairs));
    }

    static async Task<Dictionary<string, decimal>> Balances(AppFactory f)
    {
        using var s = f.Services.CreateScope(); var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        var entries = (await db.KhataEntries.IgnoreQueryFilters().ToListAsync()).ToLookup(e => e.PartyId);
        return (await db.KhataParties.IgnoreQueryFilters().ToListAsync()).ToDictionary(p => p.Name, p => entries[p.Id].Sum(e => e.Gave ? e.Amount : -e.Amount));
    }

    [Fact] public async Task ClashingNamesWaitTillToldApartAndTheFarmerSeesTheOldAmount()
    {
        using var f = new AppFactory(); var vet = await Login(f, "vet"); var farmer = await Login(f, "farmer");
        using (var s = f.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.Users.FirstAsync(u => u.Email == "farmer@demo.krushimitra.local")).PhoneNumber = "9000000001"; await db.SaveChangesAsync();
        }
        string[][] file = { new[] { "Ganpat More", "२,५००", "9000000001", "Sangola", "" }, new[] { "Sita Jadhav", "700", "", "", "" }, new[] { "Sita  Jadhav", "300", "", "", "" }, new[] { "Bad", "abc", "", "", "" } };
        var review = await (await Upload(vet, file)).Content.ReadAsStringAsync();
        Assert.DoesNotContain("Ganpat More", (await Balances(f)).Keys); // nothing is saved by looking

        var fields = Fields(review);
        var left = WebUtility.HtmlDecode(await (await Save(vet, fields)).Content.ReadAsStringAsync());
        var now = await Balances(f);
        Assert.Equal(2500m, now["Ganpat More"]); Assert.DoesNotContain("Sita Jadhav", now.Keys); Assert.Contains("Sita Jadhav", left);

        Assert.Contains("₹2,500", await Page(farmer, Regex.Match(await Page(farmer, "/DoctorAccounts"), "/DoctorAccounts/Vet/" + G).Value));

        // one keeps the name, the other is told apart by the lane
        fields = Fields(await (await Upload(vet, new[] { "Sita Jadhav", "700", "", "", "" })).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Redirect, (await Save(vet, fields)).StatusCode);
        fields = Fields(await (await Upload(vet, new[] { "Sita Jadhav", "300", "", "", "Mali vasti" })).Content.ReadAsStringAsync());
        await Save(vet, fields); // still waits: nobody has said it is another person
        Assert.DoesNotContain("Sita Jadhav (Mali vasti)", (await Balances(f)).Keys);
        fields["rows[0].Choice"] = "new";
        await Save(vet, fields); await Save(vet, fields); // a second click adds nothing
        now = await Balances(f);
        Assert.Equal(700m, now["Sita Jadhav"]); Assert.Equal(300m, now["Sita Jadhav (Mali vasti)"]);

        // the same file again adds nothing by itself
        await Save(vet, Fields(await (await Upload(vet, file)).Content.ReadAsStringAsync()));
        Assert.Equal(2500m, (await Balances(f))["Ganpat More"]);
    }
}
