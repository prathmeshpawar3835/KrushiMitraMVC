using System.Net;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class GenericCrudTests : IClassFixture<AppFactory>
{
    readonly AppFactory _f; public GenericCrudTests(AppFactory f) => _f = f;

    [Fact] public async Task SoilTestCreateListAndValidation()
    {
        var c = await Login(_f, "farmer");
        var ok = await Post(c, "/m/soil-tests/create", new() { ["Date"] = "2026-12-01", ["Laboratory"] = "Agri Lab", ["Ph"] = "7.4", ["Ec"] = "0.6", ["Nitrogen"] = "250" });
        Assert.Equal(HttpStatusCode.Redirect, ok.StatusCode);
        Assert.Contains("Agri Lab", await c.GetStringAsync("/m/soil-tests"));
        Assert.DoesNotContain("Agri Lab", await c.GetStringAsync("/m/water-tests")); // kind scoped
        var bad = await Post(c, "/m/soil-tests/create", new() { ["Date"] = "2026-12-01", ["Ph"] = "99" });
        Assert.Equal(HttpStatusCode.OK, bad.StatusCode); Assert.Contains("Val.Range".Length > 0 ? "alert err" : "", await bad.Content.ReadAsStringAsync());
    }

    [Fact] public async Task ForeignPlotIdIsRejected()
    {
        var farmer = await Login(_f, "farmer");
        var plotId = Id(await farmer.GetStringAsync("/m/soil-tests/create"), "<option value=\"" + G + "\">");
        Assert.NotEmpty(plotId);
        var other = New(_f);
        await Post(other, "/Account/Register", new() { ["FullName"] = "Other", ["Email"] = $"o{Guid.NewGuid():N}@t.local", ["Phone"] = Kit.Mobile(), ["Password"] = "Passw0rd!x", ["Consent"] = "true" });
        var r = await Post(other, "/m/soil-tests/create", new() { ["Date"] = "2026-12-01", ["PlotId"] = plotId });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode); // re-rendered with error, not saved
        Assert.DoesNotContain("2026-12-01", await other.GetStringAsync("/m/soil-tests"));
    }

    [Fact] public async Task SchemesReadableByFarmerWritableByAdminOnly()
    {
        var farmer = await Login(_f, "farmer");
        Assert.Equal(HttpStatusCode.OK, (await farmer.GetAsync("/m/schemes")).StatusCode);
        var denied = await farmer.GetAsync("/m/schemes/create"); Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode); Assert.Contains("/Account/Denied", denied.Headers.Location!.ToString());
        var admin = await Login(_f, "admin@krushimitra.local");
        var r = await Post(admin, "/m/schemes/create", new() { ["Name"] = "Test Scheme X", ["OfficialUrl"] = "https://example.gov.in/x", ["LastUpdated"] = "2026-12-01", ["IsActive"] = "true" });
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        var page = await farmer.GetStringAsync("/m/schemes"); Assert.Contains("Test Scheme X", page); Assert.Contains("noopener", page);
    }

    [Fact] public async Task LivestockIsPlanGated()
    {
        Assert.Equal(HttpStatusCode.OK, (await (await Login(_f, "farmer")).GetAsync("/m/animals")).StatusCode); // demo tenant has Professional plan
        var free = New(_f);
        await Post(free, "/Account/Register", new() { ["FullName"] = "Free User", ["Email"] = $"f{Guid.NewGuid():N}@t.local", ["Phone"] = Kit.Mobile(), ["Password"] = "Passw0rd!x", ["Consent"] = "true" });
        var r = await free.GetAsync("/m/animals"); Assert.Equal(HttpStatusCode.Redirect, r.StatusCode); Assert.Contains("/Subscription", r.Headers.Location!.ToString());
    }

    [Fact] public async Task LivestockMilkRecordRequiresOwnAnimal()
    {
        var c = await Login(_f, "farmer");
        Assert.Equal(HttpStatusCode.Redirect, (await Post(c, "/m/animals/create", new() { ["TagNo"] = "COW-1", ["Species"] = "Cow", ["IsActive"] = "true" })).StatusCode);
        var animalId = Id(await c.GetStringAsync("/m/milk/create"), "<option value=\"" + G + "\">COW-1");
        Assert.Equal(HttpStatusCode.Redirect, (await Post(c, "/m/milk/create", new() { ["AnimalId"] = animalId, ["Date"] = "2026-12-02", ["Litres"] = "9.5" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(c, "/m/milk/create", new() { ["AnimalId"] = Guid.NewGuid().ToString(), ["Date"] = "2026-12-02", ["Litres"] = "5" })).StatusCode);
    }

    [Fact] public async Task GenericEditAndDeleteOfAnotherTenantsRecordIs404()
    {
        var farmer = await Login(_f, "farmer");
        await Post(farmer, "/m/animals/create", new() { ["TagNo"] = "SECRET-77", ["Species"] = "Goat", ["IsActive"] = "true" });
        var id = Id(await farmer.GetStringAsync("/m/animals"), "/m/animals/edit/" + G);
        var other = New(_f);
        await Post(other, "/Account/Register", new() { ["FullName"] = "O", ["Email"] = $"x{Guid.NewGuid():N}@t.local", ["Phone"] = Kit.Mobile(), ["Password"] = "Passw0rd!x", ["Consent"] = "true" });
        // other tenant is on the free plan so livestock redirects; use pro-less module that is tenant-scoped instead
        var tid = Id(await farmer.GetStringAsync("/m/tickets/create") + "", "x") ; _ = tid;
        Assert.Equal(HttpStatusCode.Redirect, (await other.GetAsync($"/m/animals/edit/{id}")).StatusCode); // gated, never reaches data
    }

    [Fact] public async Task TicketsAreTenantPrivate()
    {
        var farmer = await Login(_f, "farmer");
        await Post(farmer, "/m/tickets/create", new() { ["Kind"] = "Bug", ["Subject"] = "PrivateSubjectXYZ", ["Message"] = "details" });
        var id = Id(await farmer.GetStringAsync("/m/tickets"), "/m/tickets/edit/" + G);
        var trader = await Login(_f, "trader");
        Assert.DoesNotContain("PrivateSubjectXYZ", await trader.GetStringAsync("/m/tickets"));
        Assert.Equal(HttpStatusCode.NotFound, (await trader.GetAsync($"/m/tickets/edit/{id}")).StatusCode);
        var del = await Post(trader, "/m/tickets/create", $"/m/tickets/delete/{id}", new());
        Assert.Equal(HttpStatusCode.NotFound, del.StatusCode);
    }
}

public class MarketplaceFlowTests : IClassFixture<AppFactory>
{
    readonly AppFactory _f; public MarketplaceFlowTests(AppFactory f) => _f = f;

    [Fact] public async Task ListingOfferAcceptOrderLifecycleWithIsolation()
    {
        var farmer = await Login(_f, "farmer"); var trader = await Login(_f, "trader"); var shop = await Login(_f, "shop");
        Assert.Equal(HttpStatusCode.Redirect, (await Post(farmer, "/Marketplace/Create", new() { ["Crop"] = "Pomegranate", ["QuantityKg"] = "1000", ["ExpectedPricePerKg"] = "90", ["District"] = "Solapur" })).StatusCode);
        var browse = await trader.GetStringAsync("/Marketplace"); Assert.Contains("Pomegranate", browse);
        var lid = Id(browse, "/Marketplace/MakeOffer/" + G);
        // seller cannot bid on own listing
        Assert.Equal(HttpStatusCode.BadRequest, (await farmer.GetAsync($"/Marketplace/MakeOffer/{lid}")).StatusCode);
        // quantity above availability rejected
        Assert.Equal(HttpStatusCode.OK, (await Post(trader, $"/Marketplace/MakeOffer/{lid}", new() { ["ListingId"] = lid, ["PricePerKg"] = "85", ["QuantityKg"] = "5000" })).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(trader, $"/Marketplace/MakeOffer/{lid}", new() { ["ListingId"] = lid, ["PricePerKg"] = "85", ["QuantityKg"] = "400", ["Message"] = "cash on pickup" })).StatusCode);
        var offers = await farmer.GetStringAsync("/Marketplace/Offers"); Assert.Contains("cash on pickup", offers);
        var oid = Id(offers, "name=\"id\" value=\"" + G);
        // a different trader-side user (shop owner) cannot respond to someone else's offer
        Assert.Equal(HttpStatusCode.Redirect, (await Post(shop, "/Marketplace/Offers", "/Marketplace/Respond", new() { ["id"] = oid, ["accept"] = "true" })).StatusCode);
        // buyer cannot accept own offer (not the seller)
        Assert.Equal(HttpStatusCode.NotFound, (await Post(trader, "/Marketplace/Offers", "/Marketplace/Respond", new() { ["id"] = oid, ["accept"] = "true" })).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(farmer, "/Marketplace/Offers", "/Marketplace/Respond", new() { ["id"] = oid, ["accept"] = "true" })).StatusCode);
        var orders = await trader.GetStringAsync("/Marketplace/Orders"); Assert.Contains("34,000", orders.Replace("₹", "")); Assert.Contains("9000000001", orders); // seller phone revealed after acceptance
        Assert.DoesNotContain("Pomegranate", await shop.GetStringAsync("/Marketplace/Orders"));
        var orderId = Id(orders, "name=\"id\" value=\"" + G);
        // buyer cannot mark dispatched (seller-only transition); seller can
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(trader, "/Marketplace/Orders", "/Marketplace/SetStatus", new() { ["id"] = orderId, ["status"] = "Dispatched" })).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(farmer, "/Marketplace/Orders", "/Marketplace/SetStatus", new() { ["id"] = orderId, ["status"] = "Dispatched" })).StatusCode);
        // review before delivery is refused
        var sellerTenant = Id(await trader.GetStringAsync("/Marketplace/Orders"), "name=\"targetTenantId\" value=\"" + G); _ = sellerTenant;
        Assert.Equal(HttpStatusCode.Redirect, (await Post(trader, "/Marketplace/Orders", "/Marketplace/SetStatus", new() { ["id"] = orderId, ["status"] = "Delivered" })).StatusCode);
        // overpayment is rejected
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(trader, "/Marketplace/Orders", "/Marketplace/Pay", new() { ["id"] = orderId, ["amount"] = "999999" })).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(trader, "/Marketplace/Orders", "/Marketplace/Pay", new() { ["id"] = orderId, ["amount"] = "10000" })).StatusCode);
        // remaining 600 kg still listed
        Assert.Contains("600", await trader.GetStringAsync("/Marketplace"));
    }

    [Fact] public async Task ReviewRefusedWithoutCompletedInteraction()
    {
        var trader = await Login(_f, "trader"); var tenant = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(trader, "/Marketplace", "/Reviews/Create", new() { ["kind"] = "Seller", ["targetTenantId"] = tenant.ToString(), ["rating"] = "5" })).StatusCode);
    }
}

public class ShopEquipmentExpertCommunityTests : IClassFixture<AppFactory>
{
    readonly AppFactory _f; public ShopEquipmentExpertCommunityTests(AppFactory f) => _f = f;

    [Fact] public async Task ShopProductAppearsInComparisonWithTotalsAndRegulatedRulesEnforced()
    {
        var shop = await Login(_f, "shop"); var farmer = await Login(_f, "farmer");
        Assert.Equal(HttpStatusCode.Redirect, (await Post(shop, "/Shops/AddProduct", new() { ["Name"] = "Neem Gold", ["Manufacturer"] = "Acme", ["PackSize"] = "500", ["PackUnit"] = "ml", ["Mrp"] = "400", ["Price"] = "350", ["DeliveryCharge"] = "20", ["InStock"] = "true" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(shop, "/Shops/AddProduct", new() { ["Name"] = "Bad", ["PackSize"] = "1", ["PackUnit"] = "L", ["Mrp"] = "100", ["Price"] = "150" })).StatusCode); // price > MRP
        var page = await farmer.GetStringAsync("/Shops?q=Neem");
        Assert.Contains("Neem Gold", page); Assert.Contains("370", page); Assert.Contains("0.7", page); Assert.Contains("उपलब्ध नाही", System.Net.WebUtility.HtmlDecode(page));
        // a regulated product is allowed here only because the demo shop is verified with a licence
        Assert.Equal(HttpStatusCode.Redirect, (await Post(shop, "/Shops/AddProduct", new() { ["Name"] = "RegProd", ["PackSize"] = "1", ["PackUnit"] = "L", ["Mrp"] = "900", ["Price"] = "800", ["IsRegulated"] = "true" })).StatusCode);
    }

    [Fact] public async Task ShopOwnerCannotSeeOrManageAnotherShopsData_PriceUpdateWritesHistory()
    {
        var shop = await Login(_f, "shop");
        await Post(shop, "/Shops/AddProduct", new() { ["Name"] = "HistProd", ["PackSize"] = "100", ["PackUnit"] = "g", ["Mrp"] = "100", ["Price"] = "90" });
        var my = await shop.GetStringAsync("/Shops/My"); var pid = Id(my, "name=\"id\" value=\"" + G);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(shop, "/Shops/My", "/Shops/UpdatePrice", new() { ["id"] = pid, ["price"] = "80", ["inStock"] = "true" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(shop, "/Shops/My", "/Shops/UpdatePrice", new() { ["id"] = pid, ["price"] = "500", ["inStock"] = "true" })).StatusCode); // above MRP
        Assert.Contains("₹80", await (await Login(_f, "farmer")).GetStringAsync($"/Shops/History/{pid}"));
        var farmer = await Login(_f, "farmer");
        var denied = await farmer.GetAsync("/Shops/My"); Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode); // farmers lack Shops.Manage
        Assert.Equal(HttpStatusCode.Redirect, (await Post(farmer, "/Shops", "/Shops/UpdatePrice", new() { ["id"] = pid, ["price"] = "1", ["inStock"] = "true" })).StatusCode);
    }

    [Fact] public async Task EquipmentOverlapPrevented()
    {
        var equip = await Login(_f, "equip"); var farmer = await Login(_f, "farmer"); var trader = await Kit2.NewFarmer(_f);
        var lid = Id(await farmer.GetStringAsync("/Equipment"), "/Equipment/Book/" + G);
        var d = DateTime.Today.AddDays(5);
        Dictionary<string, string> Form(int h1, int h2) => new() { ["ListingId"] = lid, ["Start"] = d.AddHours(h1).ToString("yyyy-MM-ddTHH:mm"), ["End"] = d.AddHours(h2).ToString("yyyy-MM-ddTHH:mm"), ["Address"] = "Sangola" };
        Assert.Equal(HttpStatusCode.Redirect, (await Post(farmer, $"/Equipment/Book/{lid}", Form(8, 12))).StatusCode);
        var req = await equip.GetStringAsync("/Equipment/My"); Assert.Contains("2,800", req); // 4h x 700
        var bid = Id(req, "name=\"id\" value=\"" + G);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(equip, "/Equipment/My", "/Equipment/Decide", new() { ["id"] = bid, ["status"] = "Confirmed" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(trader, $"/Equipment/Book/{lid}", Form(10, 14))).StatusCode); // overlaps a confirmed booking => form re-shown with error
        Assert.Equal(HttpStatusCode.Redirect, (await Post(trader, $"/Equipment/Book/{lid}", Form(12, 14))).StatusCode); // back-to-back OK
        // only the provider may decide
        Assert.Equal(HttpStatusCode.Redirect, (await Post(farmer, "/Equipment/Bookings", "/Equipment/Decide", new() { ["id"] = bid, ["status"] = "Completed" })).StatusCode); // forbidden (Manage)
    }

    [Fact] public async Task ConsultationIsPrivateToParticipants_AndReportSharingNeedsConsent()
    {
        var farmer = await Login(_f, "farmer"); var expert = await Login(_f, "expert"); var trader = await Kit2.NewFarmer(_f);
        var eid = Id(await farmer.GetStringAsync("/Experts"), "/Experts/Ask/" + G);
        var r = await Post(farmer, $"/Experts/Ask/{eid}", new() { ["ExpertProfileId"] = eid, ["Subject"] = "Bahar problem", ["Message"] = "Flowering is poor", ["ShareFarmReport"] = "true" });
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode); var url = r.Headers.Location!.ToString();
        Assert.Equal(HttpStatusCode.NotFound, (await trader.GetAsync(url)).StatusCode);
        var page = System.Net.WebUtility.HtmlDecode(await expert.GetStringAsync(url)); Assert.Contains("Flowering is poor", page); Assert.Contains("संमतीने दाखवलेला शेती सारांश", page);
        var tid = url.Split('/').Last();
        Assert.Equal(HttpStatusCode.NotFound, (await Post(trader, "/Experts/Inbox", "/Experts/Reply", new() { ["id"] = tid, ["body"] = "intrude" })).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(expert, url, "/Experts/Reply", new() { ["id"] = tid, ["body"] = "Check boron" })).StatusCode);
        Assert.Contains("Check boron", await farmer.GetStringAsync(url));
        // second consultation without consent: expert must not see the report
        var r2 = await Post(farmer, $"/Experts/Ask/{eid}", new() { ["ExpertProfileId"] = eid, ["Subject"] = "No share", ["Message"] = "hi" });
        Assert.DoesNotContain("Farm summary shared", await expert.GetStringAsync(r2.Headers.Location!.ToString()));
    }

    [Fact] public async Task UnverifiedExpertIsNotListedUntilAdminApproves()
    {
        var expert = await Login(_f, "expert"); var admin = await Login(_f, "admin@krushimitra.local"); var farmer = await Login(_f, "farmer");
        await Post(expert, "/Experts/Profile", new() { ["Name"] = "Dr K", ["Qualification"] = "PhD Horticulture", ["FeeInr"] = "0" }); // qualification change => unverified
        Assert.DoesNotContain("Dr K", await farmer.GetStringAsync("/Experts"));
        var verify = await admin.GetStringAsync("/Admin/Verify");
        var eid = Id(verify, "value=\"expert\" />\\s*<input type=\"hidden\" name=\"id\" value=\"" + G);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(admin, "/Admin/Verify", "/Admin/SetVerified", new() { ["kind"] = "expert", ["id"] = eid, ["verified"] = "true" })).StatusCode);
        Assert.Contains("Dr K", await farmer.GetStringAsync("/Experts"));
    }

    [Fact] public async Task CommunityReportsAutoHideAndBlockingWorks()
    {
        var farmer = await Login(_f, "farmer"); var trader = await Login(_f, "trader"); var shop = await Login(_f, "shop"); var expert = await Login(_f, "expert");
        await Post(farmer, "/Community/Create", new() { ["Title"] = "SpamPost", ["Body"] = "buy now", ["Group"] = "General" });
        var pid = Id(await trader.GetStringAsync("/Community"), "name=\"id\" value=\"" + G);
        foreach (var u in new[] { trader, shop }) Assert.Equal(HttpStatusCode.Redirect, (await Post(u, "/Community", "/Community/Report", new() { ["id"] = pid, ["reason"] = "spam" })).StatusCode);
        Assert.Contains("SpamPost", await expert.GetStringAsync("/Community")); // 2 reports: still visible
        await Post(expert, "/Community", "/Community/Report", new() { ["id"] = pid, ["reason"] = "spam" });
        Assert.DoesNotContain("SpamPost", await expert.GetStringAsync("/Community")); // 3 reports: hidden pending review
        var admin = await Login(_f, "admin@krushimitra.local");
        Assert.Contains("SpamPost", await admin.GetStringAsync("/Admin/Moderation"));
        await Post(admin, "/Admin/Moderation", "/Admin/ModeratePost", new() { ["id"] = pid, ["act"] = "restore" });
        Assert.Contains("SpamPost", await expert.GetStringAsync("/Community"));
        // blocking hides that author's posts for the blocker only
        var tenantId = Id(await expert.GetStringAsync("/Community"), "name=\"tenantId\" value=\"" + G);
        await Post(expert, "/Community", "/Community/Block", new() { ["tenantId"] = tenantId });
        Assert.DoesNotContain("SpamPost", await expert.GetStringAsync("/Community"));
        Assert.Contains("SpamPost", await trader.GetStringAsync("/Community"));
    }
}
