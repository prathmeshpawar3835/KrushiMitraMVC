using System.Net;
using KrushiMitra.Web.Services;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class SoundTests
{
    [Theory]
    [InlineData("visit:1:new", true)]
    [InlineData("pay:1", true)]
    [InlineData("vacc:a:b", true)]
    [InlineData("act:plan:1", true)]
    [InlineData("spray:1", false)]
    [InlineData("msg:1", false)]
    [InlineData(null, false)]
    public void ImmediatePushesAreNotRepeatedByTheWorker(string? key, bool sentAtOnce) => Assert.Equal(sentAtOnce, PushDispatcher.SentAtOnce(key));

    [Fact] public async Task NewTicketReachesAdminAndOpenPagesCanPollIt()
    {
        using var f = new AppFactory();
        var farmer = f.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await Post(farmer, "/Account/Login", new() { ["Email"] = "farmer@demo.krushimitra.local", ["Password"] = "Demo@12345" });
        var home = await farmer.GetStringAsync("/Notifications");
        Assert.Contains("/js/notify.js", home); Assert.Contains("data-sound-test", home);
        Assert.Equal(HttpStatusCode.OK, (await farmer.GetAsync("/js/notify.js")).StatusCode);

        await Post(farmer, "/m/tickets/create", "/m/tickets/create", new() { ["Kind"] = "1", ["Subject"] = "Sound check ticket", ["Message"] = "hello" });

        var admin = f.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await Post(admin, "/Account/Login", new() { ["Email"] = "admin@krushimitra.local", ["Password"] = "Demo@12345" });
        var latest = await admin.GetStringAsync("/Notifications/Latest");
        Assert.Contains("Sound check ticket", latest); Assert.Contains("\"at\":", latest);
    }
}
