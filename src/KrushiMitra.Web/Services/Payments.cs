using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace KrushiMitra.Web.Services;

public static class RazorpaySigner
{
    static string Hex(byte[] b) => Convert.ToHexString(b).ToLowerInvariant();
    public static string Sign(string payload, string secret) => Hex(new HMACSHA256(Encoding.UTF8.GetBytes(secret)).ComputeHash(Encoding.UTF8.GetBytes(payload)));
    static bool Eq(string a, string b) => CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a.ToLowerInvariant()), Encoding.UTF8.GetBytes(b.ToLowerInvariant()));
    /// <summary>Checkout callback: HMAC_SHA256(order_id + "|" + payment_id, key_secret).</summary>
    public static bool VerifyPayment(string orderId, string paymentId, string signature, string secret) => !string.IsNullOrEmpty(secret) && !string.IsNullOrEmpty(signature) && Eq(Sign(orderId + "|" + paymentId, secret), signature);
    /// <summary>Webhook: HMAC_SHA256(raw body, webhook_secret) compared with X-Razorpay-Signature.</summary>
    public static bool VerifyWebhook(string rawBody, string signature, string secret) => !string.IsNullOrEmpty(secret) && !string.IsNullOrEmpty(signature) && Eq(Sign(rawBody, secret), signature);
}

public static class CouponMath
{
    /// <summary>Whole-rupee discounted price; percent is clamped to 0..100 and the result never goes below zero.</summary>
    public static decimal Apply(decimal price, int percent) => Math.Max(0, Math.Round(price - price * Math.Clamp(percent, 0, 100) / 100m, 0, MidpointRounding.AwayFromZero));
}

public class RazorpayOptions { public string? KeyId { get; set; } public string? KeySecret { get; set; } public string? WebhookSecret { get; set; } public bool IsConfigured => !string.IsNullOrWhiteSpace(KeyId) && !string.IsNullOrWhiteSpace(KeySecret); public bool IsTest => KeyId?.StartsWith("rzp_test_") == true; }

public class RazorpayClient(IHttpClientFactory f, Microsoft.Extensions.Options.IOptions<RazorpayOptions> o)
{
    public RazorpayOptions Options => o.Value;
    /// <summary>Creates a Razorpay order (amount in rupees). Returns null on any failure; callers must not grant access then.</summary>
    public async Task<string?> CreateOrderAsync(decimal rupees, string receipt)
    {
        if (!Options.IsConfigured) return null;
        try
        {
            var c = f.CreateClient("razorpay"); using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.razorpay.com/v1/orders") { Content = JsonContent.Create(new { amount = (long)(rupees * 100), currency = "INR", receipt }) };
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.ASCII.GetBytes(Options.KeyId + ":" + Options.KeySecret)));
            using var r = await c.SendAsync(req); if (!r.IsSuccessStatusCode) return null;
            return JsonNode.Parse(await r.Content.ReadAsStringAsync())?["id"]?.GetValue<string>();
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { return null; }
    }
}

public static class PaymentsRegistration
{
    public static IServiceCollection AddPayments(this IServiceCollection s, IConfiguration cfg)
    {
        s.Configure<RazorpayOptions>(cfg.GetSection("Razorpay")); s.AddHttpClient("razorpay", c => c.Timeout = TimeSpan.FromSeconds(20)); s.AddScoped<RazorpayClient>(); return s;
    }
}
