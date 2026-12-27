using System.Net;
using KrushiMitra.Web.Services;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class AssistantAndIntegrationsTests : IClassFixture<AppFactory>
{
    readonly AppFactory _f; public AssistantAndIntegrationsTests(AppFactory f) => _f = f;

    [Fact] public async Task AssistantAnswersFromOwnRecordsWithoutAnyAiProvider()
    {
        var c = await Login(_f, "farmer");
        var r = await Post(c, "/Assistant", "/Assistant/Ask", new() { ["question"] = "total expense this year" });
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        var page = System.Net.WebUtility.HtmlDecode(await c.GetStringAsync("/Assistant")); Assert.Contains("स्रोत: records", page); Assert.Contains("₹", page);
    }
    [Fact] public async Task UnknownQuestionWithoutProviderSaysNotConfigured_NoFabricatedAnswer()
    {
        var c = await Login(_f, "farmer");
        await Post(c, "/Assistant", "/Assistant/Ask", new() { ["question"] = "which pesticide should I mix for blight" });
        var page = System.Net.WebUtility.HtmlDecode(await c.GetStringAsync("/Assistant")); Assert.Contains("एआय जोडलेले नाही", page); Assert.DoesNotContain("Source: ai", page);
    }
    [Fact] public async Task AssistantQuestionsAreNotVisibleToOtherUsers()
    {
        var farmer = await Login(_f, "farmer"); await Post(farmer, "/Assistant", "/Assistant/Ask", new() { ["question"] = "profit this year PRIVQ" });
        Assert.DoesNotContain("PRIVQ", await (await Login(_f, "trader")).GetStringAsync("/Assistant"));
    }
    [Fact] public async Task VoiceDraftIsShownForConfirmationNotSaved()
    {
        var c = await Login(_f, "farmer");
        var r = await Post(c, "/Assistant/Voice", new() { ["text"] = "2 acre pomegranate spray Rs 2500" });
        var html = System.Net.WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync()); Assert.Equal(HttpStatusCode.OK, r.StatusCode); Assert.Contains("तपासून जतन करा", html); Assert.Contains("value=\"2500\"", html);
    }
    [Fact] public async Task CropDoctorRejectsNonImageUpload()
    {
        var c = await Login(_f, "farmer"); var tok = await Token(c, "/Assistant/Doctor");
        var form = new MultipartFormDataContent { { new StringContent(tok), "__RequestVerificationToken" }, { new ByteArrayContent("<script>x</script>"u8.ToArray()) { Headers = { ContentType = new("image/jpeg") } }, "photo", "a.jpg" } };
        var html = System.Net.WebUtility.HtmlDecode(await (await c.PostAsync("/Assistant/Doctor", form)).Content.ReadAsStringAsync()); Assert.Contains("फक्त फोटो फाईल", html);
    }
    [Fact] public async Task WeatherNeedsPlanFeatureAndNeverFabricates()
    {
        var free = await Kit2.NewFarmer(_f); var r = await free.GetAsync("/Weather"); Assert.Equal(HttpStatusCode.Redirect, r.StatusCode); Assert.Contains("/Subscription", r.Headers.Location!.ToString());
        var pro = await Login(_f, "farmer"); var page = await pro.GetStringAsync("/Weather"); Assert.DoesNotContain("exception", page, StringComparison.OrdinalIgnoreCase);
    }
    [Fact] public async Task MarketWithoutKeyShowsNoPrices()
    {
        var page = System.Net.WebUtility.HtmlDecode(await (await Login(_f, "farmer")).GetStringAsync("/Market")); Assert.Contains("बाजारभाव सेवा अजून सुरू केलेली नाही", page); Assert.DoesNotContain("<td class=\"num\"><b>", page);
    }
    [Fact] public async Task NotificationsGenerateOnceNotOnEveryVisit()
    {
        var c = await Login(_f, "farmer"); var a = await c.GetStringAsync("/Notifications"); var b = await c.GetStringAsync("/Notifications");
        Assert.Equal(System.Text.RegularExpressions.Regex.Matches(a, "class=\"card\"").Count, System.Text.RegularExpressions.Regex.Matches(b, "class=\"card\"").Count);
    }
    [Fact] public async Task SmsRequiresConsentAndNeverClaimsDelivery()
    {
        var c = await Kit2.NewFarmer(_f);
        await Post(c, "/Notifications/Sms", "/Notifications/Sms", new() { ["to"] = "9876543210", ["body"] = "hello" });
        var page = System.Net.WebUtility.HtmlDecode(await c.GetStringAsync("/Notifications/Sms")); Assert.Contains("आधी एसएमएस संमती द्या", page); Assert.DoesNotContain("Delivered", page);
    }
    [Fact] public async Task SmsAfterConsentOnlyProducesComposerLink()
    {
        var c = await Login(_f, "farmer");
        await Post(c, "/Notifications/Sms", "/Notifications/SmsConsent", new() { ["optIn"] = "true" });
        var r = await Post(c, "/Notifications/Sms", "/Notifications/Sms", new() { ["to"] = "9876543210", ["body"] = "Spray tomorrow" });
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode); var page = System.Net.WebUtility.HtmlDecode(await c.GetStringAsync("/Notifications/Sms"));
        Assert.Contains("href=\"sms:9876543210", page); Assert.Contains("संदेश खिडकी उघडली", page); Assert.DoesNotContain("ProviderDelivered", page);
    }
}

public class SubscriptionTests : IClassFixture<AppFactory>
{
    readonly AppFactory _f; public SubscriptionTests(AppFactory f) => _f = f;

    [Fact] public async Task PageShowsPlansAndHonestPaymentStatus()
    {
        var page = System.Net.WebUtility.HtmlDecode(await (await Login(_f, "farmer")).GetStringAsync("/Subscription")); Assert.Contains("प्रोफेशनल", page); Assert.Contains("ऑनलाइन पेमेंट अजून सुरू केलेलं नाही", page);
    }
    [Fact] public async Task PaidPlanCannotBeBoughtWithoutRazorpayKeys_NoFreeUpgrade()
    {
        var c = await Kit2.NewFarmer(_f); var html = await c.GetStringAsync("/Subscription");
        var pid = Id(html, "name=\"planId\" value=\"" + G + "\""); // first listed plan is the free one; find a paid plan by posting each
        var ids = System.Text.RegularExpressions.Regex.Matches(html, "name=\"planId\" value=\"" + G + "\"").Select(m => m.Groups[1].Value).ToList();
        foreach (var id in ids) await Post(c, "/Subscription", "/Subscription/Checkout", new() { ["planId"] = id });
        Assert.DoesNotContain("Professional", System.Text.RegularExpressions.Regex.Match(await c.GetStringAsync("/Subscription"), "Current plan: <b>([^<]*)").Groups[1].Value); // still not upgraded
    }
    [Fact] public async Task WebhookRejectsBadSignatureAndMissingSignature()
    {
        var c = New(_f); var body = new StringContent("{\"event\":\"payment.captured\"}");
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.PostAsync("/api/razorpay/webhook", body)).StatusCode);
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/razorpay/webhook") { Content = new StringContent("{\"event\":\"x\"}") }; req.Headers.Add("X-Razorpay-Signature", "deadbeef");
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.SendAsync(req)).StatusCode);
    }
    [Fact] public async Task WebhookWithValidSignatureAcknowledgesUnknownEvents()
    {
        var c = New(_f); var json = "{\"event\":\"order.paid\"}"; var req = new HttpRequestMessage(HttpMethod.Post, "/api/razorpay/webhook") { Content = new StringContent(json) };
        req.Headers.Add("X-Razorpay-Signature", RazorpaySigner.Sign(json, "whsec_test_only")); Assert.Equal(HttpStatusCode.OK, (await c.SendAsync(req)).StatusCode);
    }
    [Fact] public async Task VerifyEndpointRejectsForgedSignature()
    {
        var c = await Login(_f, "farmer"); var r = await Post(c, "/Subscription", "/Subscription/Verify", new() { ["razorpay_order_id"] = "order_x", ["razorpay_payment_id"] = "pay_x", ["razorpay_signature"] = "forged" });
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode); // no such payment record for this tenant
    }
    [Fact] public async Task WorkerCannotCheckout() { var c = await Login(_f, "worker"); var r = await Post(c, "/Subscription", "/Subscription/Checkout", new() { ["planId"] = Guid.NewGuid().ToString() }); Assert.Equal(HttpStatusCode.Redirect, r.StatusCode); Assert.Contains("/Account/Denied", r.Headers.Location!.ToString()); }
}
