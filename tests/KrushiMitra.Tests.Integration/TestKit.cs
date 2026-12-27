using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace KrushiMitra.Tests.Integration;

public static class Kit
{
    static int _mobiles = 10000;
    /// <summary>A mobile number no other test account has.</summary>
    public static string Mobile() => "98000" + Interlocked.Increment(ref _mobiles);
    static readonly Regex Tok = new("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
    public static HttpClient New(AppFactory f) => f.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
    public static async Task<string> Token(HttpClient c, string url) => Tok.Match(await c.GetStringAsync(url)).Groups[1].Value;
    public static async Task<HttpClient> Login(AppFactory f, string who)
    {
        var c = New(f); var email = who.Contains('@') ? who : $"{who}@demo.krushimitra.local";
        var r = await c.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string> { ["Email"] = email, ["Password"] = "Demo@12345", ["__RequestVerificationToken"] = await Token(c, "/Account/Login") }));
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode); return c;
    }
    /// <summary>GETs formUrl for a token, then POSTs data to postUrl.</summary>
    public static async Task<HttpResponseMessage> Post(HttpClient c, string formUrl, string postUrl, Dictionary<string, string> d)
    { d["__RequestVerificationToken"] = await Token(c, formUrl); return await c.PostAsync(postUrl, new FormUrlEncodedContent(d)); }
    public static Task<HttpResponseMessage> Post(HttpClient c, string url, Dictionary<string, string> d) => Post(c, url, url, d);
    public static string Id(string html, string pattern) => Regex.Match(html, pattern).Groups[1].Value;
    public const string G = "([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})";
}

public static class Kit2
{
    /// <summary>Registers a brand-new farmer tenant (free plan) and returns its signed-in client.</summary>
    public static async Task<HttpClient> NewFarmer(AppFactory f)
    {
        var c = Kit.New(f);
        var r = await Kit.Post(c, "/Account/Register", new() { ["FullName"] = "Other Farmer", ["Email"] = $"n{Guid.NewGuid():N}@t.local", ["Phone"] = Kit.Mobile(), ["Password"] = "Passw0rd!x", ["Consent"] = "true" });
        Assert.Equal(System.Net.HttpStatusCode.Redirect, r.StatusCode); return c;
    }
}

public class SignInCookieTests
{
    [Fact] public void PackedPermissionsMatchExactly()
    {
        var packed = KrushiMitra.Web.Security.Claims.Pack(new[] { ("Farms", "View"), ("Farms", "Add"), ("MyFarms", "Delete"), ("Dairy", "View") });
        Assert.True(KrushiMitra.Web.Security.Claims.Allows(packed, "Farms", "Add"));
        Assert.False(KrushiMitra.Web.Security.Claims.Allows(packed, "Farms", "Delete"));
        Assert.False(KrushiMitra.Web.Security.Claims.Allows(packed, "Farm", "View"));
        Assert.False(KrushiMitra.Web.Security.Claims.Allows(packed, "Dairy", "Manage"));
        Assert.False(KrushiMitra.Web.Security.Claims.Allows(null, "Farms", "View"));
    }

    [Fact] public async Task FarmerSignInCookieStaysSmall()
    {
        using var f = new AppFactory(); var c = Kit.New(f);
        var r = await Kit.Post(c, "/Account/Login", new() { ["Email"] = "farmer@demo.krushimitra.local", ["Password"] = "Demo@12345" });
        var size = r.Headers.GetValues("Set-Cookie").Where(x => x.StartsWith(".AspNetCore.Identity")).Sum(x => x.Split(';')[0].Length);
        Assert.InRange(size, 1, 6000); // servers such as IIS reject a request header near 16 KB
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/MyDairy")).StatusCode);
    }
}
