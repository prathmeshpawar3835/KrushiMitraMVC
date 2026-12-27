using System.Net;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class PlatformTests : IClassFixture<AppFactory>
{
    readonly AppFactory _f; public PlatformTests(AppFactory f) => _f = f;

    static async Task<HttpResponseMessage> Upload(HttpClient c, byte[] data, string name, string type = "application/pdf")
    {
        var tok = await Token(c, "/Documents");
        return await c.PostAsync("/Documents/Upload", new MultipartFormDataContent { { new StringContent(tok), "__RequestVerificationToken" }, { new StringContent("Land"), "category" }, { new ByteArrayContent(data) { Headers = { ContentType = new(type) } }, "file", name } });
    }
    static readonly byte[] Pdf = "%PDF-1.4\n1 0 obj<<>>endobj\n%%EOF"u8.ToArray();

    [Fact] public async Task DocumentUploadDownloadAndTenantIsolation()
    {
        var a = await Login(_f, "farmer"); Assert.Equal(HttpStatusCode.Redirect, (await Upload(a, Pdf, "7-12 extract.pdf")).StatusCode);
        var list = await a.GetStringAsync("/Documents"); Assert.Contains("7-12 extract.pdf", list);
        var id = Id(list, "/Documents/Download/" + G);
        var dl = await a.GetAsync($"/Documents/Download/{id}"); Assert.Equal(HttpStatusCode.OK, dl.StatusCode); Assert.Equal("application/pdf", dl.Content.Headers.ContentType!.MediaType); Assert.Equal(Pdf, await dl.Content.ReadAsByteArrayAsync());
        var other = await Kit2.NewFarmer(_f); Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/Documents/Download/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Post(other, "/Documents", $"/Documents/Delete/{id}", new())).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(a, "/Documents", $"/Documents/Delete/{id}", new())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await a.GetAsync($"/Documents/Download/{id}")).StatusCode);
    }
    [Fact] public async Task SpoofedAndDisallowedUploadsAreRejected()
    {
        var a = await Login(_f, "farmer");
        foreach (var (bytes, name) in new[] { ("<script>alert(1)</script>"u8.ToArray(), "x.pdf"), (Pdf, "x.exe"), (Pdf, "x.png"), ("MZ\0\0"u8.ToArray(), "x.jpg") })
        { var before = await a.GetStringAsync("/Documents"); await Upload(a, bytes, name); Assert.DoesNotContain(name, await a.GetStringAsync("/Documents")); _ = before; }
    }
    [Fact] public async Task PathTraversalInFileNameIsHarmless()
    {
        var a = await Login(_f, "farmer"); await Upload(a, Pdf, "..\\..\\evil.pdf"); var list = await a.GetStringAsync("/Documents"); Assert.DoesNotContain("..\\..", list);
    }

    [Fact] public async Task FreePlanIsLimitedToOneFarm()
    {
        var c = await Kit2.NewFarmer(_f);
        var r1 = await Post(c, "/Farms/Create", new() { ["Name"] = "First", ["AreaAcres"] = "2" }); Assert.Equal(HttpStatusCode.Redirect, r1.StatusCode);
        var r2 = await Post(c, "/Farms/Create", new() { ["Name"] = "Second", ["AreaAcres"] = "2" }); Assert.Equal(HttpStatusCode.OK, r2.StatusCode); Assert.Contains("allows only 1 farm", await r2.Content.ReadAsStringAsync());
        Assert.DoesNotContain("Second", await c.GetStringAsync("/Farms"));
    }
    [Fact] public async Task FreePlanIsLimitedToOnePlot()
    {
        var c = await Kit2.NewFarmer(_f); await Post(c, "/Farms/Create", new() { ["Name"] = "F", ["AreaAcres"] = "2" });
        var fid = Id(await c.GetStringAsync("/Farms"), "/Farms/AddPlot/" + G);
        var r = await Post(c, $"/Farms/AddPlot/{fid}", new() { ["FarmId"] = fid, ["Name"] = "Extra", ["AreaAcres"] = "1" }); Assert.Equal(HttpStatusCode.OK, r.StatusCode); Assert.Contains("allows only 1 plot", await r.Content.ReadAsStringAsync());
    }

    [Fact] public async Task PrivacyExportContainsOnlyOwnData()
    {
        var f = await Login(_f, "farmer"); var r = await Post(f, "/Privacy", "/Privacy/Export", new()); Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var json = await r.Content.ReadAsStringAsync(); Assert.Contains("Sangola", json); // demo farm data
        var other = await Kit2.NewFarmer(_f); var oj = await (await Post(other, "/Privacy", "/Privacy/Export", new())).Content.ReadAsStringAsync(); Assert.DoesNotContain("Sangola", oj);
    }
    [Fact] public async Task AccountDeletionNeedsPasswordThenBlocksLogin()
    {
        var email = $"del{Guid.NewGuid():N}@t.local"; var c = New(_f);
        await Post(c, "/Account/Register", new() { ["FullName"] = "Del Me", ["Email"] = email, ["Phone"] = Kit.Mobile(), ["Password"] = "Passw0rd!x", ["Consent"] = "true" });
        await Post(c, "/Privacy", "/Privacy/Delete", new() { ["password"] = "wrong" }); Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/Privacy")).StatusCode); // still signed in
        var del = await Post(c, "/Privacy", "/Privacy/Delete", new() { ["password"] = "Passw0rd!x" }); Assert.Equal(HttpStatusCode.Redirect, del.StatusCode);
        var again = New(_f); var login = await Post(again, "/Account/Login", new() { ["Email"] = email, ["Password"] = "Passw0rd!x" }); Assert.Equal(HttpStatusCode.OK, login.StatusCode); // no redirect => rejected
    }
    [Fact] public async Task SuperAdminCannotDeleteViaSelfService()
    {
        var a = await Login(_f, "admin@krushimitra.local"); await Post(a, "/Privacy", "/Privacy/Delete", new() { ["password"] = "Demo@12345" });
        var again = await Login(_f, "admin@krushimitra.local"); Assert.NotNull(again);
    }

    [Fact] public async Task AdminCouponsCreateValidateAndAccessControl()
    {
        var admin = await Login(_f, "admin@krushimitra.local"); var code = "T" + Guid.NewGuid().ToString("N")[..6].ToUpper();
        Assert.Equal(HttpStatusCode.Redirect, (await Post(admin, "/Admin/Coupons", new() { ["code"] = code, ["percent"] = "20", ["maxUses"] = "5", ["days"] = "10" })).StatusCode);
        Assert.Contains(code, await admin.GetStringAsync("/Admin/Coupons"));
        await Post(admin, "/Admin/Coupons", new() { ["code"] = "BAD!", ["percent"] = "500", ["maxUses"] = "1", ["days"] = "1" }); Assert.DoesNotContain("BAD!", await admin.GetStringAsync("/Admin/Coupons"));
        var farmer = await Login(_f, "farmer"); Assert.Equal(HttpStatusCode.Redirect, (await farmer.GetAsync("/Admin/Coupons")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await farmer.GetAsync("/Admin/Settings")).StatusCode);
        var s = await admin.GetStringAsync("/Admin/Settings"); Assert.Contains("not configured", s); Assert.DoesNotContain("whsec_test_only", s);
    }
    [Fact] public async Task HelpPageIsPublic() => Assert.Equal(HttpStatusCode.OK, (await New(_f).GetAsync("/Help")).StatusCode);
}
