using System.Net;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class MobileLoginTests
{
    static Task<HttpResponseMessage> SignIn(HttpClient c, string who, string password = "Demo@12345") => Post(c, "/Account/Login", new() { ["Email"] = who, ["Password"] = password });

    [Theory]
    [InlineData("9000000001")]
    [InlineData("+91 90000 00001")]
    [InlineData("९००००००००१")]
    [InlineData("farmer@demo.krushimitra.local")]
    public async Task SignsInWithMobileNumberOrEmail(string who)
    {
        using var f = new AppFactory(); var c = New(f);
        Assert.Equal(HttpStatusCode.Redirect, (await SignIn(c, who)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/Khata")).StatusCode);
    }

    [Fact] public async Task WrongNumberOrPasswordIsRefusedAndANumberCannotBeRegisteredTwice()
    {
        using var f = new AppFactory(); await Login(f, "farmer");
        Assert.Equal(HttpStatusCode.OK, (await SignIn(New(f), "9999999999")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SignIn(New(f), "9000000001", "wrong-password")).StatusCode);

        var again = await Post(New(f), "/Account/Register", new() { ["AccountType"] = "Farmer", ["FullName"] = "Second", ["Email"] = "second@example.com", ["Phone"] = "+91 9000000001", ["Password"] = "Secret@12345", ["Consent"] = "true" });
        Assert.Contains("या मोबाईल नंबरचं खातं आधीच आहे", WebUtility.HtmlDecode(await again.Content.ReadAsStringAsync()));
    }

    [Fact] public async Task AFarmerWithoutEmailCanRegisterAndSignInWithTheMobileNumber()
    {
        using var f = new AppFactory(); await Login(f, "farmer");
        foreach (var phone in new[] { "9111100001", "9111100002" }) // two people without email must not collide
            Assert.Equal(HttpStatusCode.Redirect, (await Post(New(f), "/Account/Register", new() { ["AccountType"] = "Farmer", ["FullName"] = "No Mail", ["Email"] = "", ["Phone"] = phone, ["Password"] = "Secret@12345", ["Consent"] = "true" })).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await SignIn(New(f), "9111100002", "Secret@12345")).StatusCode);
        var shortNumber = await Post(New(f), "/Account/Register", new() { ["AccountType"] = "Farmer", ["FullName"] = "No Mail", ["Email"] = "", ["Phone"] = "12345", ["Password"] = "Secret@12345", ["Consent"] = "true" });
        Assert.Equal(HttpStatusCode.OK, shortNumber.StatusCode);
    }
}
