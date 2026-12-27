// Local load tester: dotnet run --project tests/KrushiMitra.Tests.Performance -- <baseUrl> <users> <secondsPerUser> <email> <password>
// Each virtual user signs in once, then loops over read-only pages. Reports p50/p95/p99, throughput and error rate.
using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;

var baseUrl = args.ElementAtOrDefault(0) ?? "http://localhost:5080"; var users = int.Parse(args.ElementAtOrDefault(1) ?? "20"); var seconds = int.Parse(args.ElementAtOrDefault(2) ?? "15");
var email = args.ElementAtOrDefault(3) ?? "farmer@demo.krushimitra.local"; var password = args.ElementAtOrDefault(4) ?? Environment.GetEnvironmentVariable("LOAD_PASSWORD") ?? "";
string[] pages = { "/", "/Farms", "/Finance", "/Inventory", "/Reports", "/Diary", "/m/soil-tests", "/Marketplace", "/Shops", "/Help" };
var times = new System.Collections.Concurrent.ConcurrentBag<double>(); int ok = 0, fail = 0, loginFail = 0;
var deadline = DateTime.UtcNow.AddSeconds(seconds);

async Task User(int n)
{
    var h = new HttpClientHandler { CookieContainer = new CookieContainer(), AllowAutoRedirect = false }; using var c = new HttpClient(h) { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(30) };
    try
    {
        var form = await c.GetStringAsync("/Account/Login"); var tok = Regex.Match(form, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        var r = await c.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string> { ["Email"] = email, ["Password"] = password, ["__RequestVerificationToken"] = tok }));
        if (r.StatusCode != HttpStatusCode.Redirect) { Interlocked.Increment(ref loginFail); return; }
    }
    catch { Interlocked.Increment(ref loginFail); return; }
    var i = n;
    while (DateTime.UtcNow < deadline)
    {
        var sw = Stopwatch.StartNew();
        try { using var r = await c.GetAsync(pages[i++ % pages.Length]); sw.Stop(); times.Add(sw.Elapsed.TotalMilliseconds); if (r.StatusCode == HttpStatusCode.OK) Interlocked.Increment(ref ok); else Interlocked.Increment(ref fail); }
        catch { Interlocked.Increment(ref fail); }
    }
}

if (string.IsNullOrEmpty(password)) { Console.WriteLine("Password required (arg 5 or LOAD_PASSWORD)."); return 2; }
var wall = Stopwatch.StartNew(); await Task.WhenAll(Enumerable.Range(0, users).Select(User)); wall.Stop();
var s = times.OrderBy(x => x).ToArray(); double P(double p) => s.Length == 0 ? 0 : s[Math.Min(s.Length - 1, (int)Math.Ceiling(p * s.Length) - 1)];
Console.WriteLine($"users={users} duration={wall.Elapsed.TotalSeconds:0.0}s requests={ok + fail} ok={ok} errors={fail} loginFailures={loginFail}");
Console.WriteLine($"throughput={(ok + fail) / wall.Elapsed.TotalSeconds:0.0} req/s  p50={P(.5):0}ms p95={P(.95):0}ms p99={P(.99):0}ms max={(s.Length == 0 ? 0 : s[^1]):0}ms errorRate={(ok + fail == 0 ? 100 : 100.0 * fail / (ok + fail)):0.00}%");
return 0;
