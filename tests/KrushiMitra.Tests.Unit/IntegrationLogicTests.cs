using KrushiMitra.Web.Controllers;
using KrushiMitra.Web.Services;

namespace KrushiMitra.Tests.Unit;

public class IntegrationLogicTests
{
    const string Secret = "unit-test-secret";
    [Fact] public void PaymentSignatureRoundTrip() { var sig = RazorpaySigner.Sign("order_1|pay_1", Secret); Assert.True(RazorpaySigner.VerifyPayment("order_1", "pay_1", sig, Secret)); }
    [Fact] public void HmacKnownVector() => Assert.Equal("f7bc83f430538424b13298e6aa6fb143ef4d59a14946175997479dbc2d1a3cd8", RazorpaySigner.Sign("The quick brown fox jumps over the lazy dog", "key"));
    [Fact] public void PaymentSignatureRejectsTamper() { var sig = RazorpaySigner.Sign("order_1|pay_1", Secret); Assert.False(RazorpaySigner.VerifyPayment("order_1", "pay_2", sig, Secret)); Assert.False(RazorpaySigner.VerifyPayment("order_1", "pay_1", sig, "other")); Assert.False(RazorpaySigner.VerifyPayment("order_1", "pay_1", "", Secret)); }
    [Fact] public void EmptySecretNeverVerifies() => Assert.False(RazorpaySigner.VerifyPayment("o", "p", RazorpaySigner.Sign("o|p", ""), ""));
    [Fact] public void WebhookSignature() { var body = "{\"event\":\"payment.captured\"}"; Assert.True(RazorpaySigner.VerifyWebhook(body, RazorpaySigner.Sign(body, Secret), Secret)); Assert.False(RazorpaySigner.VerifyWebhook(body + " ", RazorpaySigner.Sign(body, Secret), Secret)); }
    [Theory] [InlineData(999, 0, 999)] [InlineData(999, 10, 899)] [InlineData(499, 100, 0)] [InlineData(499, 150, 0)] [InlineData(499, -5, 499)] public void CouponMath_(decimal p, int pct, decimal exp) => Assert.Equal(exp, CouponMath.Apply(p, pct));

    [Fact] public void WeatherParse()
    {
        var r = WeatherService.Parse("{\"daily\":{\"time\":[\"2026-12-18\",\"2026-12-19\"],\"temperature_2m_max\":[31.5,30],\"temperature_2m_min\":[18,17.2],\"precipitation_sum\":[0,12.4],\"precipitation_probability_max\":[5,85],\"wind_speed_10m_max\":[9,14]}}");
        Assert.True(r.Ok); Assert.Equal(2, r.Days.Count); Assert.Equal(12.4m, r.Days[1].RainMm); Assert.Equal(85, r.Days[1].RainProbability);
    }
    [Fact] public void WeatherParseGarbageIsNotOk() { Assert.False(WeatherService.Parse("not json").Ok); Assert.False(WeatherService.Parse("{}").Ok); }
    [Fact] public void WeatherParseToleratesNullEntries() { var r = WeatherService.Parse("{\"daily\":{\"time\":[\"2026-12-18\"],\"temperature_2m_max\":[null],\"temperature_2m_min\":[null],\"precipitation_sum\":[null],\"precipitation_probability_max\":[null],\"wind_speed_10m_max\":[null]}}"); Assert.True(r.Ok); Assert.Equal(0, r.Days[0].MaxTemp); }

    [Fact] public void MarketParse()
    {
        var r = MarketDataService.Parse("{\"records\":[{\"state\":\"Maharashtra\",\"district\":\"Pune\",\"market\":\"Pune\",\"commodity\":\"Onion\",\"variety\":\"Local\",\"arrival_date\":\"17/12/2026\",\"min_price\":\"1200\",\"max_price\":\"2000\",\"modal_price\":\"1700\"},{\"commodity\":\"Bad\",\"modal_price\":\"0\"}]}");
        Assert.True(r.Ok); Assert.Single(r.Rows); Assert.Equal(1700, r.Rows[0].ModalPrice); Assert.Equal(new DateTime(2026, 12, 17), r.Rows[0].Date);
    }
    [Fact] public void MarketParseBad() => Assert.False(MarketDataService.Parse("[]").Ok);

    [Fact] public void FileSnifferMagicBytes()
    {
        Assert.Equal("image/jpeg", FileSniffer.ImageMime(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0 })); Assert.Equal("image/png", FileSniffer.ImageMime(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0, 0, 0, 0, 0 }));
        Assert.Null(FileSniffer.ImageMime("<script>alert(1)</script>"u8.ToArray())); Assert.Null(FileSniffer.ImageMime(new byte[] { 1 }));
        Assert.True(FileSniffer.IsPdf("%PDF-1.7"u8.ToArray())); Assert.False(FileSniffer.IsPdf("MZ......"u8.ToArray()));
    }
}
