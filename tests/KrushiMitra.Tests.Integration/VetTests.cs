using System.Net;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class VetTests
{
    static string Text(string html) => WebUtility.HtmlDecode(html);

    static async Task<HttpClient> RegisterVet(AppFactory f, string name, string village, string taluka)
    {
        var c = New(f);
        var r = await Post(c, "/Account/Register", new() { ["AccountType"] = "Vet", ["FullName"] = name, ["Email"] = $"v{Guid.NewGuid():N}@t.local", ["Phone"] = Kit.Mobile(), ["Password"] = "Passw0rd!x", ["Consent"] = "true", ["Village"] = village, ["Taluka"] = taluka, ["District"] = "Solapur" });
        Assert.Equal("/Vets/Profile", r.Headers.Location!.ToString());
        var saved = await Post(c, "/Vets/Profile", new() { ["Name"] = name, ["Phone"] = "9876500000", ["Qualification"] = "BVSc", ["RegistrationNumber"] = "MH-1", ["Village"] = village, ["Taluka"] = taluka, ["District"] = "Solapur", ["VisitFee"] = "200", ["IsListed"] = "true" });
        Assert.Equal("/Vets/Home", saved.Headers.Location!.ToString());
        return c;
    }

    [Fact] public async Task FarmersSeeOnlyApprovedVetsOfTheirTalukaOrVillage()
    {
        using var f = new AppFactory(); var farmer = await Login(f, "farmer"); var admin = await Login(f, "admin@krushimitra.local");
        var near = await RegisterVet(f, "Dr Near", "Mahud", " sangola ");
        await RegisterVet(f, "Dr Far", "Mohol", "Mohol");
        Assert.DoesNotContain("Dr Near", await farmer.GetStringAsync("/Vets")); // not approved yet

        var queue = await admin.GetStringAsync("/Admin/Verify");
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(queue, "value=\"vet\" /><input type=\"hidden\" name=\"id\" value=\"" + G + "\""))
            await Post(admin, "/Admin/Verify", "/Admin/SetVerified", new() { ["kind"] = "vet", ["id"] = m.Groups[1].Value, ["verified"] = "true" });

        var taluka = await farmer.GetStringAsync("/Vets");
        Assert.Contains("Dr Near", taluka); Assert.Contains("tel:9876500000", taluka); Assert.DoesNotContain("Dr Far", taluka);
        Assert.DoesNotContain("Dr Near", await farmer.GetStringAsync("/Vets?scope=village")); // same taluka, other village
        Assert.Contains("Dr Near", await farmer.GetStringAsync("/m/animals"));               // shown beside the animals

        // changing the phone number needs a fresh approval
        await Post(near, "/Vets/Profile", new() { ["Name"] = "Dr Near", ["Phone"] = "9876511111", ["Qualification"] = "BVSc", ["RegistrationNumber"] = "MH-1", ["Village"] = "Mahud", ["Taluka"] = "Sangola", ["District"] = "Solapur", ["IsListed"] = "true" });
        Assert.DoesNotContain("Dr Near", await farmer.GetStringAsync("/Vets"));
    }

    [Fact] public async Task VetHasOwnUdhariVahiAndNoFarmScreens()
    {
        using var f = new AppFactory(); var vet = await RegisterVet(f, "Dr Book", "Mahud", "Sangola");
        Assert.Equal("/Vets/Home", (await vet.GetAsync("/")).Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.Redirect, (await Post(vet, "/Khata", "/Khata/AddParty", new() { ["Name"] = "Vet customer", ["Kind"] = "Customer" })).StatusCode);
        Assert.Contains("Vet customer", await vet.GetStringAsync("/Khata"));
        Assert.DoesNotContain("Vet customer", await (await Login(f, "farmer")).GetStringAsync("/Khata"));
        foreach (var url in new[] { "/Farms", "/Finance", "/m/animals", "/Admin" }) Assert.Contains("Denied", (await vet.GetAsync(url)).Headers.Location?.ToString() ?? "");
        Assert.DoesNotContain("href=\"/Vets\"", await vet.GetStringAsync("/Vets/Home"));
    }
}
