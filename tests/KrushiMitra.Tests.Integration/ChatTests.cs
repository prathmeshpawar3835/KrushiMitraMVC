using System.Net;
using System.Text.Json;
using KrushiMitra.Web.Services;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class ChatTests
{
    [Fact] public async Task FloatingChatIsOnFarmerPagesAndAnswersAsJson()
    {
        using var f = new AppFactory(); var c = await Login(f, "farmer");
        Assert.Contains("id=\"chatFab\"", await c.GetStringAsync("/"));
        Assert.DoesNotContain("id=\"chatFab\"", await c.GetStringAsync("/Assistant"));
        var token = await Token(c, "/");
        async Task<string> Ask(string q)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "/Assistant/Chat") { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["question"] = q }) };
            req.Headers.Add("RequestVerificationToken", token);
            var r = await c.SendAsync(req); Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            return JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.GetProperty("answer").GetString()!;
        }
        Assert.Contains("₹", await Ask("या महिन्यात एकूण खर्च किती?"));           // from the farmer's own records
        Assert.Contains("एआय अजून जोडलेलं नाही", await Ask("द्राक्ष छाटणी कधी करावी?")); // no key: says so
        Assert.Contains("खर्च", await c.GetStringAsync("/Assistant/Recent") is var j ? JsonDocument.Parse(j).RootElement[0].GetProperty("question").GetString()! : "");
    }

    [Fact] public async Task GeminiReplyPartsAreJoinedAndKeyGoesInHeader()
    {
        HttpRequestMessage? seen = null;
        var http = new HttpClient(new Stub(r => seen = r, """{"candidates":[{"content":{"parts":[{"text":"hidden","thought":true},{"text":"नमस्"},{"text":"कार"}]}}],"usageMetadata":{"totalTokenCount":7}}"""));
        var res = await new GeminiProvider(http, new() { Name = "Gemini", Model = "m", ApiKey = "test-key" }).CompleteAsync(new AiRequest("s", "u"));
        Assert.True(res.Ok); Assert.Equal("नमस्कार", res.Text);
        Assert.Equal("test-key", seen!.Headers.GetValues("x-goog-api-key").Single()); Assert.DoesNotContain("test-key", seen.RequestUri!.ToString());
    }

    sealed class Stub(Action<HttpRequestMessage> see, string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) { see(r); return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) }); }
    }
}
