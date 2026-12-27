using System.Net;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class MenuTests
{
    static async Task<string> Page(HttpClient c, string url) => WebUtility.HtmlDecode(await c.GetStringAsync(url));
    static async Task<Guid> UserId(AppFactory f, string email) { using var s = f.Services.CreateScope(); return await s.ServiceProvider.GetRequiredService<AppDbContext>().Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync(); }

    [Fact] public async Task AdminChoosesWhichMenusAUserSeesAndTheirPagesAreClosedToo()
    {
        using var f = new AppFactory(); var farmer = await Login(f, "farmer"); var admin = await Login(f, "admin@krushimitra.local");
        var id = await UserId(f, "farmer@demo.krushimitra.local");
        Assert.Contains("href=\"/Loans\"", await Page(farmer, "/"));
        var screen = await Page(admin, $"/Admin/Menu/{id}");
        Assert.Contains("value=\"/Loans\"", screen); Assert.DoesNotContain("value=\"/VetWork/Create\"", screen); // only what the role allows

        // everything except Loans stays ticked
        var show = System.Text.RegularExpressions.Regex.Matches(screen, "name=\"show\" value=\"([^\"]+)\"").Select(m => m.Groups[1].Value).Where(u => u != "/Loans").ToList();
        var form = show.Select(u => new KeyValuePair<string, string>("show", u)).Append(new("__RequestVerificationToken", await Token(admin, $"/Admin/Menu/{id}")));
        Assert.Equal(HttpStatusCode.Redirect, (await admin.PostAsync($"/Admin/Menu/{id}", new FormUrlEncodedContent(form))).StatusCode);

        Assert.DoesNotContain("href=\"/Loans\"", await Page(farmer, "/"));
        Assert.Contains("href=\"/Finance\"", await Page(farmer, "/"));
        var closed = await farmer.GetAsync("/Loans");
        Assert.Contains("/Account/Denied", closed.Headers.Location?.ToString());
        Assert.Equal(HttpStatusCode.OK, (await farmer.GetAsync("/Finance")).StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, (await farmer.GetAsync($"/Admin/Menu/{id}")).StatusCode); // only the admin decides
    }

    [Fact] public async Task DoctorsChatOffersPracticeQuestionsAndAnswersThemFromRecords()
    {
        using var f = new AppFactory(); var vet = await Login(f, "vet"); var farmer = await Login(f, "farmer");
        var page = await Page(vet, "/Vets/Home");
        Assert.Contains("शेतकऱ्यांकडे माझे किती बाकी आहेत?", page);
        Assert.Contains("आज कोणत्या भेटी बाकी आहेत?", page);
        Assert.DoesNotContain("आज कोणत्या भेटी बाकी आहेत?", await Page(farmer, "/"));
        foreach (var (question, expected) in new[] { ("आज कोणत्या भेटी बाकी आहेत?", "भेटी"), ("शेतकऱ्यांकडे माझे किती बाकी आहेत?", "₹"), ("या महिन्यात माझी किती कमाई झाली?", "बिले"), ("कोणती औषधे संपत आली आहेत?", "औषध") })
        {
            var r = await Post(vet, "/Vets/Home", "/Assistant/Chat", new() { ["question"] = question });
            Assert.Contains(expected, System.Text.Json.JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.GetProperty("answer").GetString());
        }
    }
}
