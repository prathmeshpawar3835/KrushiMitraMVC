using System.Net;
using System.Text.RegularExpressions;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class LanguageTests
{
    // names in the demo data ("Tractor with rotavator", "Shinde Tractor Services") are stored text, not labels
    [Theory] [InlineData("mr")] [InlineData("hi")]
    public async Task ScreensHaveNoLeftoverEnglishLabels(string culture)
    {
        using var f = new AppFactory();
        foreach (var (who, urls) in new[] {
            ("farmer", "/Marketplace /Marketplace/Orders /Marketplace/Offers /Marketplace/Mine /Equipment /Equipment/Bookings /Experts /Experts/Inbox /Shops /Shops/Orders /Inventory/Create /Market /Labour/AddWorker /Finance/Create"),
            ("admin@krushimitra.local", "/Admin/Users /Admin/Plans /Admin/Coupons /Admin/Moderation /Admin/Audit /Admin/RoleList /Admin/Settings /Admin/Verify /Admin/Tickets") })
        {
            var c = await Login(f, who);
            await Post(c, "/Account/Login", "/Home/SetLanguage", new() { ["culture"] = culture, ["returnUrl"] = "/" });
            foreach (var url in urls.Split(' '))
            {
                var res = await c.GetAsync(url); Assert.True(res.IsSuccessStatusCode, $"{who} {url}: {(int)res.StatusCode} {res.Headers.Location}");
                var html = WebUtility.HtmlDecode(await res.Content.ReadAsStringAsync());
                var text = Regex.Replace(Regex.Replace(html, @"<(script|style|svg)\b.*?</\1>", " ", RegexOptions.Singleline), "<[^>]+>", "\n");
                var english = Regex.Match(text, @"\b(Orders|Offers|Equipment|Bookings|Received|Buying|Selling|Cancel|Delete|Reply|Status|Manufacturer|Product|Market|Module|Users|Roles|Coupons|Moderation|Daily|Monthly|Tractor|Delivery|Price|Free|Active|configured)\b(?! with| Services)");
                Assert.False(english.Success, $"{culture} {url}: {english.Value} in [{text.Substring(Math.Max(0, english.Index - 80), 120)}]");
            }
        }
    }

    [Fact] public async Task FormMistakesAreExplainedInTheChosenLanguage()
    {
        using var f = new AppFactory(); var c = New(f);
        await Post(c, "/Account/Login", "/Home/SetLanguage", new() { ["culture"] = "mr", ["returnUrl"] = "/" });
        foreach (var url in new[] { "/Account/Login", "/Account/Register" })
        {
            var html = WebUtility.HtmlDecode(await (await Post(c, url, url, new())).Content.ReadAsStringAsync());
            var errors = Regex.Matches(html, @"(?:class=""alert err[^""]*""|field-validation-error[^>]*)>([^<]+)<").Select(m => m.Groups[1].Value).ToList();
            Assert.NotEmpty(errors);
            Assert.All(errors, e => Assert.DoesNotMatch("[A-Za-z]{3,}", e));
        }
    }
}
