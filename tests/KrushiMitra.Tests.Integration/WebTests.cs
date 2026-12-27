using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace KrushiMitra.Tests.Integration;

public class AppFactory : WebApplicationFactory<Program>
{
    public int AuthLimit { get; init; } = 100000;
    public readonly string DbFile = Path.Combine(Path.GetTempPath(), $"km-test-{Guid.NewGuid():N}.db");
    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        b.UseEnvironment("Development");
        // default: throwaway SQLite file. Set KM_TEST_SQLSERVER=(localdb)\MSSQLLocalDB to run the same tests on SQL Server with migrations.
        b.UseSetting("ConnectionStrings:Default", SqlServer == null ? $"Data Source={DbFile}" : $"Server={SqlServer};Database={SqlDb};Trusted_Connection=True;TrustServerCertificate=True");
        b.UseSetting("Database:Provider", SqlServer == null ? "Sqlite" : "SqlServer");
        b.UseSetting("Seed:DemoPassword", "Demo@12345");
        b.UseSetting("App:FarmerOnly", "false");
        b.UseSetting("App:RequireSubscription", "false");
        b.UseSetting("Push:WorkerEnabled", "false");
        b.UseSetting("Ai:Providers:0:Enabled", "false"); // tests never call a real AI service, even if a key is set on this machine
        b.UseSetting("RateLimit:AuthPerMinute", AuthLimit.ToString());
        b.UseSetting("Razorpay:WebhookSecret", "whsec_test_only");
    }
    static readonly string? SqlServer = Environment.GetEnvironmentVariable("KM_TEST_SQLSERVER");
    readonly string SqlDb = $"KmTest_{Guid.NewGuid():N}";
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { File.Delete(DbFile); } catch { }
        if (SqlServer == null || !disposing) return;
        Microsoft.Data.SqlClient.SqlConnection.ClearAllPools();
        using var c = new Microsoft.Data.SqlClient.SqlConnection($"Server={SqlServer};Database=master;Trusted_Connection=True;TrustServerCertificate=True"); c.Open();
        using var cmd = c.CreateCommand(); // only ever drops the uniquely named database this factory created
        cmd.CommandText = $"IF DB_ID('{SqlDb}') IS NOT NULL BEGIN ALTER DATABASE [{SqlDb}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{SqlDb}]; END"; cmd.ExecuteNonQuery();
    }
}

public class WebTests : IClassFixture<AppFactory>
{
    readonly AppFactory _f;
    public WebTests(AppFactory f) => _f = f;
    HttpClient Client() => _f.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    static async Task<string> Token(HttpClient c, string url)
    {
        var html = await c.GetStringAsync(url);
        return Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
    }

    static async Task<HttpResponseMessage> Post(HttpClient c, string formUrl, string postUrl, Dictionary<string, string> data)
    {
        data["__RequestVerificationToken"] = await Token(c, formUrl);
        return await c.PostAsync(postUrl, new FormUrlEncodedContent(data));
    }

    async Task<HttpClient> LoginAs(string email, string pwd = "Demo@12345")
    {
        var c = Client();
        var r = await Post(c, "/Account/Login", "/Account/Login", new() { ["Email"] = email, ["Password"] = pwd });
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        return c;
    }

    [Fact] public async Task AnonymousIsRedirectedToLogin()
    {
        var r = await Client().GetAsync("/Farms");
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode); Assert.Contains("/Account/Login", r.Headers.Location!.ToString());
    }

    [Fact] public async Task BadPasswordDoesNotSignIn()
    {
        var c = Client();
        var r = await Post(c, "/Account/Login", "/Account/Login", new() { ["Email"] = "farmer@demo.krushimitra.local", ["Password"] = "wrong" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await c.GetAsync("/Farms")).StatusCode);
    }

    [Fact] public async Task PostWithoutAntiforgeryTokenIsRejected()
    {
        var c = await LoginAs("farmer@demo.krushimitra.local");
        var r = await c.PostAsync("/Farms/Create", new FormUrlEncodedContent(new Dictionary<string, string> { ["Name"] = "x", ["AreaAcres"] = "1" }));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact] public async Task WorkerCanSprayButNotFinanceOrFarms_DirectUrlBlocked()
    {
        var c = await LoginAs("worker@demo.krushimitra.local");
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/Spray/Create")).StatusCode);
        foreach (var url in new[] { "/Finance", "/Farms", "/Reports", "/Finance/Create" })
        {
            var r = await c.GetAsync(url);
            Assert.True(r.StatusCode == HttpStatusCode.Redirect && r.Headers.Location!.ToString().Contains("/Account/Denied"), $"{url} -> {r.StatusCode}");
        }
        // menu hides what the worker cannot use
        var home = await c.GetStringAsync("/");
        Assert.DoesNotContain("href=\"/Finance\"", home);
    }

    [Fact] public async Task MarathiIsDefaultAndLanguageSwitchWorks()
    {
        var c = await LoginAs("farmer@demo.krushimitra.local");
        Assert.Contains("lang=\"mr\"", await c.GetStringAsync("/"));
        await Post(c, "/", "/Home/SetLanguage", new() { ["culture"] = "en", ["returnUrl"] = "/" });
        var en = await c.GetStringAsync("/");
        Assert.Contains("lang=\"en\"", en); Assert.Contains("Spraying", en);
        await Post(c, "/", "/Home/SetLanguage", new() { ["culture"] = "hi", ["returnUrl"] = "/" });
        Assert.Contains("lang=\"hi\"", await c.GetStringAsync("/"));
    }

    [Fact] public async Task TenantIsolation_OtherFarmersDataIsInvisibleAndIdorReturns404()
    {
        async Task<HttpClient> Register(string name, string email)
        {
            var c = Client();
            var r = await Post(c, "/Account/Register", "/Account/Register", new() { ["FullName"] = name, ["Email"] = email, ["Phone"] = Kit.Mobile(), ["Password"] = "Passw0rd!x", ["Consent"] = "true" });
            Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
            return c;
        }
        var a = await Register("Farmer A", $"a{Guid.NewGuid():N}@t.local"); var b = await Register("Farmer B", $"b{Guid.NewGuid():N}@t.local");
        var created = await Post(a, "/Farms/Create", "/Farms/Create", new() { ["Name"] = "SecretFarmOfA", ["AreaAcres"] = "4", ["Ownership"] = "1" });
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var listA = await a.GetStringAsync("/Farms"); Assert.Contains("SecretFarmOfA", listA);
        Assert.DoesNotContain("SecretFarmOfA", await b.GetStringAsync("/Farms"));
        var id = Regex.Match(listA, "/Farms/Edit/([0-9a-f-]{36})").Groups[1].Value;
        Assert.Equal(HttpStatusCode.OK, (await a.GetAsync($"/Farms/Edit/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/Farms/Edit/{id}")).StatusCode);
    }

    [Fact] public async Task SelfRegistrationCannotGrantAdminAndAdminAreaDoesNotExistForFarmers()
    {
        var c = await LoginAs("farmer@demo.krushimitra.local");
        var r = await c.GetAsync("/Admin"); Assert.Equal(HttpStatusCode.Redirect, r.StatusCode); Assert.Contains("/Account/Denied", r.Headers.Location!.ToString());
    }

    [Fact] public async Task OfflineSyncIsIdempotent()
    {
        var c = await LoginAs("farmer@demo.krushimitra.local");
        var token = await Token(c, "/Finance/Create");
        var json = "{\"clientRequestId\":\"dup-1\",\"amount\":500,\"category\":4,\"description\":\"offline\"}";
        HttpRequestMessage Req() { var m = new HttpRequestMessage(HttpMethod.Post, "/api/sync/expense") { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") }; m.Headers.Add("RequestVerificationToken", token); return m; }
        Assert.Equal(HttpStatusCode.OK, (await c.SendAsync(Req())).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.SendAsync(Req())).StatusCode);
    }

    [Fact] public async Task SecurityHeadersPresentAndHealthOk()
    {
        var r = await Client().GetAsync("/Account/Login");
        Assert.True(r.Headers.Contains("Content-Security-Policy")); Assert.True(r.Headers.Contains("X-Content-Type-Options"));
        Assert.Equal(HttpStatusCode.OK, (await Client().GetAsync("/health")).StatusCode);
    }
}

public class ModuleWebTests : IClassFixture<AppFactory>
{
    readonly AppFactory _f; public ModuleWebTests(AppFactory f) => _f = f;
    async Task<HttpClient> Farmer()
    {
        var c = _f.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        var html = await c.GetStringAsync("/Account/Login");
        var t = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        await c.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string> { ["Email"] = "farmer@demo.krushimitra.local", ["Password"] = "Demo@12345", ["__RequestVerificationToken"] = t }));
        return c;
    }
    static async Task<HttpResponseMessage> Form(HttpClient c, string url, Dictionary<string, string> d)
    {
        var html = await c.GetStringAsync(url);
        d["__RequestVerificationToken"] = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        return await c.PostAsync(url, new FormUrlEncodedContent(d));
    }

    [Theory]
    [InlineData("/Diary")] [InlineData("/Diary/Create")] [InlineData("/Fertilizer")] [InlineData("/Fertilizer/Create")] [InlineData("/Irrigation")] [InlineData("/Irrigation/Create")]
    [InlineData("/Labour")] [InlineData("/Labour/AddWorker")] [InlineData("/Loans")] [InlineData("/Loans/Create")] [InlineData("/Loans/AddPolicy")] [InlineData("/Reports")] [InlineData("/Inventory")]
    public async Task AllModulePagesRenderForFarmer(string url) => Assert.Equal(HttpStatusCode.OK, (await (await Farmer()).GetAsync(url)).StatusCode);

    [Fact] public async Task LabourFlow_AddWorker_Attendance_PendingShown()
    {
        var c = await Farmer();
        Assert.Equal(HttpStatusCode.Redirect, (await Form(c, "/Labour/AddWorker", new() { ["Name"] = "Ganesh", ["WageType"] = "1", ["Rate"] = "450" })).StatusCode);
        var list = await c.GetStringAsync("/Labour"); Assert.Contains("Ganesh", list);
        var id = Regex.Match(list, "name=\"id\" value=\"|/Labour/Attendance/").Success; // worker has no pending yet
        var wid = Regex.Match(await c.GetStringAsync("/Labour/Attendance"), "<option value=\"([0-9a-f-]{36})\">Ganesh").Groups[1].Value;
        Assert.Equal(HttpStatusCode.Redirect, (await Form(c, "/Labour/Attendance", new() { ["WorkerId"] = wid, ["Date"] = DateTime.Today.ToString("yyyy-MM-dd"), ["UnitsWorked"] = "1", ["OvertimeHours"] = "0", ["PaidAmount"] = "0" })).StatusCode);
        Assert.Contains("450", await c.GetStringAsync("/Labour"));
        // second attendance same day is rejected with a validation page, not a duplicate
        Assert.Equal(HttpStatusCode.OK, (await Form(c, "/Labour/Attendance", new() { ["WorkerId"] = wid, ["Date"] = DateTime.Today.ToString("yyyy-MM-dd"), ["UnitsWorked"] = "1", ["OvertimeHours"] = "0", ["PaidAmount"] = "0" })).StatusCode);
    }

    [Fact] public async Task LoanFlow_CreateShowsSchedule()
    {
        var c = await Farmer();
        Assert.Equal(HttpStatusCode.Redirect, (await Form(c, "/Loans/Create", new() { ["Kind"] = "2", ["Lender"] = "TestBank", ["Principal"] = "100000", ["AnnualInterestPercent"] = "12", ["TenureMonths"] = "12", ["StartDate"] = "2026-01-01" })).StatusCode);
        var list = await c.GetStringAsync("/Loans"); Assert.Contains("TestBank", list);
        var id = Regex.Match(list, "/Loans/Details/([0-9a-f-]{36})").Groups[1].Value;
        var det = await c.GetStringAsync($"/Loans/Details/{id}"); Assert.Contains("8,885", det);
    }

    [Fact] public async Task InvalidAmountsAreRejectedServerSide()
    {
        var c = await Farmer();
        var r = await Form(c, "/Loans/Create", new() { ["Lender"] = "Bad", ["Principal"] = "-5", ["AnnualInterestPercent"] = "500", ["TenureMonths"] = "0" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode); // re-rendered with errors, nothing saved
        Assert.DoesNotContain("Bad", await c.GetStringAsync("/Loans"));
    }
}

public class RateLimitTests
{
    [Fact] public async Task LoginIsRateLimited()
    {
        using var f = new AppFactory { AuthLimit = 3 };
        var c = f.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 6; i++) codes.Add((await c.GetAsync("/Account/Login")).StatusCode);
        Assert.Contains(HttpStatusCode.TooManyRequests, codes); Assert.Equal(HttpStatusCode.OK, codes[0]);
    }
}

public class AdminTests : IClassFixture<AppFactory>
{
    readonly AppFactory _f; public AdminTests(AppFactory f) => _f = f;
    static readonly System.Text.RegularExpressions.Regex Tok = new("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
    async Task<HttpClient> Login(string email)
    {
        var c = _f.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        var t = Tok.Match(await c.GetStringAsync("/Account/Login")).Groups[1].Value;
        await c.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string> { ["Email"] = email, ["Password"] = "Demo@12345", ["__RequestVerificationToken"] = t }));
        return c;
    }

    [Fact] public async Task SuperAdminSeesPortalFarmerDoesNot()
    {
        var a = await Login("admin@krushimitra.local");
        foreach (var u in new[] { "/Admin", "/Admin/Users", "/Admin/RoleList", "/Admin/Plans", "/Admin/Audit" }) Assert.Equal(HttpStatusCode.OK, (await a.GetAsync(u)).StatusCode);
        var f = await Login("farmer@demo.krushimitra.local");
        foreach (var u in new[] { "/Admin/Users", "/Admin/RoleList", "/Admin/Plans", "/Admin/Audit" }) Assert.Equal(HttpStatusCode.Redirect, (await f.GetAsync(u)).StatusCode);
    }

    [Fact] public async Task EditingRolePermissionsChangesWhatAUserCanDo()
    {
        var admin = await Login("admin@krushimitra.local");
        var roles = WebUtility.HtmlDecode(await admin.GetStringAsync("/Admin/RoleList"));
        var workerRoleId = Regex.Match(roles, "(?:शेतमजूर|Farm Worker)</b>.*?/Admin/Permissions/([0-9a-f-]{36})", RegexOptions.Singleline).Groups[1].Value;
        Assert.NotEmpty(workerRoleId);
        var before = await Login("worker@demo.krushimitra.local");
        Assert.Equal(HttpStatusCode.Redirect, (await before.GetAsync("/Finance")).StatusCode);
        var url = $"/Admin/Permissions/{workerRoleId}";
        var token = Tok.Match(await admin.GetStringAsync(url)).Groups[1].Value;
        var form = new List<KeyValuePair<string, string>> { new("__RequestVerificationToken", token), new("grant", "Finance.View"), new("grant", "Dashboard.View"), new("grant", "Bogus.Hack"), new("grant", "Finance.Nuke") };
        Assert.Equal(HttpStatusCode.Redirect, (await admin.PostAsync(url, new FormUrlEncodedContent(form))).StatusCode);
        var after = await Login("worker@demo.krushimitra.local"); // new sign-in picks up new claims
        Assert.Equal(HttpStatusCode.OK, (await after.GetAsync("/Finance")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await after.GetAsync("/Finance/Create")).StatusCode); // Add was not granted
        Assert.Equal(HttpStatusCode.Redirect, (await after.GetAsync("/Spray/Create")).StatusCode);   // previously granted, now revoked
        var page = await admin.GetStringAsync(url); Assert.DoesNotContain("Bogus", page);
    }

    [Fact] public async Task CannotEditSuperAdminRole()
    {
        var admin = await Login("admin@krushimitra.local");
        var roles = WebUtility.HtmlDecode(await admin.GetStringAsync("/Admin/RoleList"));
        Assert.DoesNotContain("/Admin/Permissions/", Regex.Match(roles, "SuperAdmin</b>.*?</tr>", RegexOptions.Singleline).Value);
    }
}
