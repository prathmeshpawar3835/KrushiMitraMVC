using System.Net;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Web.Services;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class DairyTests
{
    [Theory]
    [InlineData(5, 10, 1, 10)]
    [InlineData(11, 10, 11, 20)]
    [InlineData(31, 10, 21, 31)]
    [InlineData(30, 7, 22, 31)]
    [InlineData(16, 15, 16, 31)]
    public void PaymentCyclesCoverTheWholeMonth(int day, int days, int from, int to)
    {
        var c = DairyMath.Cycle(new DateTime(2026, 12, day), days);
        Assert.Equal((from, to), (c.From.Day, c.To.Day));
    }

    [Fact] public void RateFollowsFatAndSnf()
    {
        var r = new DairyRate { BaseFat = 3.5m, BaseSnf = 8.5m, BaseRate = 33m, FatStep = 0.3m, SnfStep = 0.2m };
        Assert.Equal(34.3m, DairyMath.Rate(r, 4.0m, 8.4m)); // 33 + 5 steps of fat - 1 step of SNF
        Assert.Equal(0m, DairyMath.Rate(new DairyRate { BaseFat = 10, BaseRate = 1, FatStep = 5 }, 1, 0)); // never negative
    }

    /// <summary>A key with no translation shows up on the page as itself.</summary>
    static void Untranslated(string html, string url) => Assert.False(System.Text.RegularExpressions.Regex.IsMatch(html, @"\b(Dy|Sub|Help)\.[A-Z][A-Za-z0-9]*"), url + ": " + System.Text.RegularExpressions.Regex.Match(html, @"\b(Dy|Sub|Help)\.[A-Za-z0-9]+").Value);

    static async Task<HttpClient> RegisterDairy(AppFactory f, string name)
    {
        var c = New(f);
        var r = await Post(c, "/Account/Register", new() { ["AccountType"] = "Dairy", ["FullName"] = name, ["BusinessName"] = name, ["Email"] = $"d{Guid.NewGuid():N}@t.local", ["Phone"] = Kit.Mobile(), ["Password"] = "Passw0rd!x", ["Consent"] = "true" });
        Assert.Equal("/Dairy/Settings", r.Headers.Location!.ToString());
        await Post(c, "/Dairy/Settings", new() { ["name"] = name, ["cycleDays"] = "10" });
        await Post(c, "/Dairy/Rates", "/Dairy/AddRate", new() { ["milkType"] = "Cow", ["effectiveFrom"] = "2026-01-01", ["baseFat"] = "3.5", ["baseSnf"] = "8.5", ["baseRate"] = "33", ["fatStep"] = "0.3", ["snfStep"] = "0.2" });
        return c;
    }

    static async Task<string> AddMember(HttpClient dairy, string name, string phone)
    {
        var r = await Post(dairy, "/Dairy/Members", "/Dairy/SaveMember", new() { ["Name"] = name, ["Phone"] = phone, ["MilkType"] = "Cow", ["IsActive"] = "true" });
        return Id(r.Headers.Location!.ToString(), G);
    }

    /// <summary>The farmer enters the code printed on the member card; only then is the account theirs to see.</summary>
    static async Task Link(HttpClient farmer, HttpClient dairy, string member)
    {
        var code = Id(await dairy.GetStringAsync($"/Dairy/Card/{member}"), @"letter-spacing:3px"">(\d{6})<");
        await Post(farmer, "/MyDairy", "/MyDairy/Link", new() { ["code"] = code });
    }

    static Task<HttpResponseMessage> Collect(HttpClient dairy, string litres) =>
        Post(dairy, "/Dairy/Collect", new() { ["code"] = "1", ["date"] = IndiaTime.Now.ToString("yyyy-MM-dd"), ["shift"] = "Morning", ["litres"] = litres, ["fat"] = "4.0", ["snf"] = "8.5" });

    [Fact] public async Task OneFarmerWithTwoDairiesSeesBothAndTheDairiesNeverSeeEachOther()
    {
        using var f = new AppFactory();
        var mobile = Kit.Mobile();
        var farmer = New(f);
        await Post(farmer, "/Account/Register", new() { ["FullName"] = "Milk Farmer", ["Email"] = $"m{Guid.NewGuid():N}@t.local", ["Phone"] = mobile, ["Password"] = "Passw0rd!x", ["Consent"] = "true" });
        var a = await RegisterDairy(f, "Alpha Dairy"); var b = await RegisterDairy(f, "Beta Dairy");
        var inA = await AddMember(a, "Milk Farmer A", "+91 " + mobile); var inB = await AddMember(b, "Milk Farmer B", mobile);

        // having the phone number is not enough until the dairy's code is entered
        Assert.DoesNotContain("Alpha Dairy", await farmer.GetStringAsync("/MyDairy"));
        await Post(farmer, "/MyDairy", "/MyDairy/Link", new() { ["code"] = "000000" });
        Assert.Equal(HttpStatusCode.NotFound, (await farmer.GetAsync($"/MyDairy/Details/{inA}")).StatusCode);
        await Link(farmer, a, inA); await Link(farmer, b, inB);
        await Collect(a, "10"); await Collect(b, "4");
        await Collect(a, "10"); // the same shift twice is refused
        var sheet = await a.GetStringAsync("/Dairy/Collect?shift=Morning");
        Assert.Contains("34.50", sheet); Assert.Contains("345.00", sheet); Assert.DoesNotContain("690.00", sheet);
        Assert.DoesNotContain("Beta", sheet); Assert.DoesNotContain("Milk Farmer B", await a.GetStringAsync("/Dairy/Members"));
        Assert.Equal(HttpStatusCode.NotFound, (await a.GetAsync($"/Dairy/Member/{inB}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Post(a, "/Dairy/Members", "/Dairy/PayMember", new() { ["memberId"] = inB, ["amount"] = "1" })).StatusCode);

        var mine = await farmer.GetStringAsync("/MyDairy");
        Assert.Contains("Alpha Dairy", mine); Assert.Contains("Beta Dairy", mine);
        var one = await farmer.GetStringAsync($"/MyDairy/Details/{inA}");
        Assert.Contains("345.00", one); Assert.DoesNotContain("138.00", one);
        var alerts = await farmer.GetStringAsync("/Notifications/Latest");
        Assert.Contains("Alpha Dairy", alerts); Assert.Contains("Beta Dairy", alerts);

        // a farmer cannot open the dairy's books, and another farmer sees nothing
        Assert.Contains("Denied", (await farmer.GetAsync("/Dairy")).Headers.Location?.ToString() ?? "");
        var other = await Kit2.NewFarmer(f);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/MyDairy/Details/{inA}")).StatusCode);
        Assert.DoesNotContain("Alpha Dairy", await other.GetStringAsync("/MyDairy"));

        // payment brings the balance down
        await Post(a, "/Dairy/Members", "/Dairy/PayMember", new() { ["memberId"] = inA, ["amount"] = "345" });
        Assert.Contains("−345.00", await a.GetStringAsync($"/Dairy/Member/{inA}"));
    }

    [Fact] public async Task FarmerSeesAdvanceAndPurchaseHistoryAndCanAskTheDairy()
    {
        using var f = new AppFactory(); var mobile = Kit.Mobile();
        var farmer = New(f);
        await Post(farmer, "/Account/Register", new() { ["FullName"] = "History Farmer", ["Email"] = $"h{Guid.NewGuid():N}@t.local", ["Phone"] = mobile, ["Password"] = "Passw0rd!x", ["Consent"] = "true" });
        var d = await RegisterDairy(f, "Delta Dairy"); var member = await AddMember(d, "History Member", mobile);
        await Link(farmer, d, member);
        await Collect(d, "10");
        await Post(d, "/Dairy/Stock", "/Dairy/SaveStock", new() { ["name"] = "Sarki pend", ["unit"] = "kg", ["quantity"] = "100", ["price"] = "30" });
        var stock = Id(await d.GetStringAsync($"/Dairy/Member/{member}"), "<option value=\"" + G + "\">Sarki pend");
        var page = $"/Dairy/Member/{member}";
        await Post(d, page, "/Dairy/Adjust", new() { ["memberId"] = member, ["kind"] = "Feed", ["amount"] = "0", ["stockId"] = stock, ["quantity"] = "5" });
        await Post(d, page, "/Dairy/Adjust", new() { ["memberId"] = member, ["kind"] = "Deduction", ["amount"] = "77", ["note"] = "Wrong cut" });
        var wrong = System.Text.RegularExpressions.Regex.Matches(await d.GetStringAsync(page), "<form[^>]*/Dairy/DeleteAdjustment/" + G + "(?:(?!</form>)[\\s\\S])*?</form>").Single(m => System.Net.WebUtility.HtmlDecode(m.Value).Contains("₹77</span>")).Groups[1].Value;

        // the farmer asks for an advance; the dairy accepts it once, and a second answer changes nothing
        var mine = $"/MyDairy/Details/{member}";
        await Post(farmer, mine, $"/MyDairy/Ask/{member}", new() { ["kind"] = "Advance", ["amount"] = "500", ["message"] = "School fees" });
        var list = await d.GetStringAsync("/Dairy/Requests");
        Assert.Contains("School fees", list);
        var request = Id(list, "/Dairy/Answer/" + G);
        await Post(d, "/Dairy/Requests", $"/Dairy/Answer/{request}", new() { ["accept"] = "true", ["amount"] = "500", ["reply"] = "Collect tomorrow" });
        await Post(d, "/Dairy/Requests", $"/Dairy/Answer/{request}", new() { ["accept"] = "true", ["amount"] = "500" });
        Assert.Contains("Collect tomorrow", await farmer.GetStringAsync(mine));

        await Post(d, page, $"/Dairy/DeleteAdjustment/{wrong}", new());
        var history = await farmer.GetStringAsync("/MyDairy/History");
        Assert.Contains("Sarki pend", history); Assert.Contains("School fees", history); Assert.Contains("Wrong cut", history); // removed, still listed
        var csv = await farmer.GetStringAsync($"/MyDairy/Csv/{member}");
        Assert.Contains("\"Sarki pend\",5,\"\",-150,195", csv); Assert.Contains("\"Wrong cut\",-77,195,yes", csv);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(csv, ",Advance,"));
        Assert.Contains("-305", csv); // 345 milk - 150 feed - 500 advance
        foreach (var url in new[] { "/MyDairy", mine, "/MyDairy/History" }) Untranslated(await farmer.GetStringAsync(url), url);
        foreach (var url in new[] { page, "/Dairy/Requests", $"/Dairy/History/{member}" }) Untranslated(await d.GetStringAsync(url), url);
        Assert.Contains("Sarki pend", await d.GetStringAsync($"/Dairy/History/{member}"));
        Assert.DoesNotContain("Sarki pend", await farmer.GetStringAsync("/MyDairy/History?type=Advance"));

        // nobody else can read or write this account
        var other = await Kit2.NewFarmer(f);
        Assert.DoesNotContain("Sarki pend", await other.GetStringAsync($"/MyDairy/History/{member}"));
        Assert.Equal(HttpStatusCode.NotFound, (await Post(other, "/MyDairy", $"/MyDairy/Ask/{member}", new() { ["kind"] = "Other", ["message"] = "x" })).StatusCode);
        var rival = await RegisterDairy(f, "Rival Dairy");
        Assert.Equal(HttpStatusCode.NotFound, (await rival.GetAsync($"/Dairy/History/{member}")).StatusCode);
        Assert.DoesNotContain("School fees", await rival.GetStringAsync("/Dairy/Requests"));
    }

    [Theory]
    [InlineData(0, 1000)]    // the whole advance comes back at once
    [InlineData(500, 2500)]  // only one installment is held back
    public void SuggestedPaymentHoldsBackOnlyTheInstallment(int installment, int expected)
    {
        var m = new DairyMember { Installment = installment }; var day = new DateTime(2026, 12, 5);
        var s = DairyMath.Statement(m, new DateTime(2026, 12, 1), new DateTime(2026, 12, 10),
            new[] { new DairyCollection { Date = day, Amount = 3000 } }, new[] { new DairyAdjustment { Date = day, Kind = KrushiMitra.Domain.Common.DairyAdjustKind.Advance, Amount = 2000 } }, Array.Empty<DairyPayment>());
        Assert.Equal(expected, DairyMath.Suggested(s));
        var paid = DairyMath.Statement(m, s.From, s.To, s.Milk, s.Adjustments, new[] { new DairyPayment { Date = day, Amount = expected } });
        Assert.Equal(0, DairyMath.Suggested(paid)); // paying once settles this bill
    }

    [Fact] public async Task StaffOnlyCollectsAndLockedPeriodsStayClosed()
    {
        using var f = new AppFactory(); var d = await RegisterDairy(f, "Epsilon Dairy");
        var member = await AddMember(d, "Lock Member", Kit.Mobile());
        var yesterday = IndiaTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
        var mobile = Kit.Mobile();
        await Post(d, "/Dairy/Settings", "/Dairy/AddStaff", new() { ["name"] = "Counter Boy", ["phone"] = mobile, ["password"] = "Passw0rd!x" });
        var staff = New(f);
        await Post(staff, "/Account/Login", new() { ["Email"] = mobile, ["Password"] = "Passw0rd!x" });
        Assert.Equal("/Dairy/Collect", (await staff.GetAsync("/")).Headers.Location!.ToString());
        var counter = await staff.GetStringAsync("/Dairy/Collect"); Assert.Contains("Lock Member", counter); Assert.DoesNotContain("href=\"/Dairy/Rates\"", counter);
        await Collect(staff, "6");
        Assert.Contains("207.00", await d.GetStringAsync("/Dairy/Collect?shift=Morning"));
        foreach (var url in new[] { "/Dairy", "/Dairy/Members", "/Dairy/Reports", "/Dairy/Payouts", $"/Dairy/Member/{member}", "/Dairy/Settings" })
            Assert.Contains("Denied", (await staff.GetAsync(url)).Headers.Location?.ToString() ?? "");

        // an offline entry may arrive twice; different figures for the same shift are refused
        async Task<string> Offline(string litres)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "/Dairy/Collect") { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["code"] = "1", ["date"] = yesterday, ["shift"] = "Evening", ["litres"] = litres, ["fat"] = "4.0", ["snf"] = "8.5", ["__RequestVerificationToken"] = await Token(staff, "/Dairy/Collect") }) };
            req.Headers.Add("X-Offline", "1");
            return await (await staff.SendAsync(req)).Content.ReadAsStringAsync();
        }
        Assert.Contains("true", await Offline("2")); Assert.Contains("true", await Offline("2")); Assert.Contains("Dy.Already", await Offline("3"));

        await Post(d, "/Dairy/Reports", "/Dairy/Lock", new() { ["upto"] = yesterday });
        var page = $"/Dairy/Member/{member}";
        await Post(d, page, "/Dairy/Adjust", new() { ["memberId"] = member, ["kind"] = "Advance", ["amount"] = "999", ["date"] = yesterday });
        Assert.DoesNotContain("999.00", await d.GetStringAsync(page + $"?from={yesterday}"));
        var old = Id(await d.GetStringAsync($"/Dairy/Collect?date={yesterday}&shift=Evening"), "/Dairy/DeleteCollection/" + G);
        await Post(d, page, $"/Dairy/DeleteCollection/{old}", new());
        Assert.Contains("69.00", await d.GetStringAsync($"/Dairy/Collect?date={yesterday}&shift=Evening"));

        // a bonus is given once per period, and paying everything leaves nothing to pay
        var period = new Dictionary<string, string> { ["from"] = yesterday, ["to"] = IndiaTime.Now.ToString("yyyy-MM-dd"), ["perLitre"] = "1", ["minFat"] = "0" };
        await Post(d, "/Dairy/Reports", "/Dairy/Bonus", new(period)); await Post(d, "/Dairy/Reports", "/Dairy/Bonus", new(period));
        var statement = await d.GetStringAsync($"/Dairy/History/{member}?type=Bonus");
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(System.Net.WebUtility.HtmlDecode(statement), @"\+₹8<"));
        var pay = new Dictionary<string, string> { ["from"] = period["from"], ["to"] = period["to"], ["ids"] = member, ["mode"] = "Cash" };
        await Post(d, "/Dairy/Payouts", "/Dairy/PayAll", new(pay));
        Assert.DoesNotContain($"value=\"{member}\"", await d.GetStringAsync($"/Dairy/Payouts?from={period["from"]}&to={period["to"]}"));
        await Post(d, "/Dairy/Expenses", "/Dairy/AddExpense", new() { ["kind"] = "Electricity", ["amount"] = "321" });
        Assert.Contains("321", await d.GetStringAsync("/Dairy/Reports"));

        // removed staff cannot sign in again
        var id = Id(await d.GetStringAsync("/Dairy/Settings"), "/Dairy/RemoveStaff/" + G);
        await Post(d, "/Dairy/Settings", $"/Dairy/RemoveStaff/{id}", new());
        var again = New(f);
        Assert.Equal(HttpStatusCode.OK, (await Post(again, "/Account/Login", new() { ["Email"] = mobile, ["Password"] = "Passw0rd!x" })).StatusCode);
    }

    [Fact] public async Task EveryDairyScreenOpensAndTheDailyWorkflowRuns()
    {
        using var f = new AppFactory(); var d = await RegisterDairy(f, "Gamma Dairy");
        await AddMember(d, "Member One", Kit.Mobile());
        await Collect(d, "5");
        var c = await Post(d, "/Dairy/Customers", "/Dairy/SaveCustomer", new() { ["Name"] = "Tea Shop", ["DailyLitres"] = "3", ["RatePerLitre"] = "50", ["IsActive"] = "true" });
        var customer = Id(c.Headers.Location!.ToString(), G);
        await Post(d, "/Dairy/Customers", "/Dairy/DeliverToday", new());
        await Post(d, "/Dairy/Customers", "/Dairy/DeliverToday", new()); // second press adds nothing
        Assert.Contains("150", await d.GetStringAsync($"/Dairy/Customer/{customer}"));
        await Post(d, "/Dairy/Sales", "/Dairy/AddSale", new() { ["kind"] = "Union", ["item"] = "Union tanker", ["quantity"] = "5", ["amount"] = "200" });
        await Post(d, "/Dairy/Stock", "/Dairy/SaveStock", new() { ["name"] = "Pellet", ["unit"] = "kg", ["quantity"] = "100", ["minQuantity"] = "10", ["price"] = "25" });
        await Post(d, "/Dairy/Messages", "/Dairy/Send", new() { ["text"] = "Holiday tomorrow" });

        foreach (var url in new[] { "/Dairy", "/Dairy/Collect", "/Dairy/Members", "/Dairy/Customers", "/Dairy/Sales", "/Dairy/Stock", "/Dairy/Rates", "/Dairy/Reports", "/Dairy/Messages", "/Dairy/Settings", "/Dairy/Requests", "/Dairy/Payouts", "/Dairy/Expenses", "/MyDairy/Animals", "/Khata", "/Help", "/Notifications", "/Subscription" })
        {
            var r = await d.GetAsync(url);
            Assert.True(r.IsSuccessStatusCode, $"{url} -> {(int)r.StatusCode} {r.Headers.Location}");
            Untranslated(await r.Content.ReadAsStringAsync(), url);
        }
        var csv = await d.GetStringAsync("/Dairy/Csv");
        Assert.Contains("Member One", csv);
        Assert.Contains("Union tanker", await d.GetStringAsync("/Dairy/Sales"));
        Assert.Contains("Denied", (await d.GetAsync("/Farms")).Headers.Location?.ToString() ?? "");
        Assert.Equal("/Dairy", (await d.GetAsync("/")).Headers.Location!.ToString());
    }
}
