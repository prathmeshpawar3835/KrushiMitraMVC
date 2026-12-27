using System.Net;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class AccountAndRecordTests
{
    static AppDbContext Db(AppFactory f) => f.Services.CreateScope().ServiceProvider.GetRequiredService<AppDbContext>();

    static async Task<HttpResponseMessage> SignIn(HttpClient c, string who, string password) =>
        await Post(c, "/Account/Login", new() { ["Email"] = who, ["Password"] = password });

    [Fact] public async Task PasswordCanBeChangedAndAdminCanSetANewOne()
    {
        using var f = new AppFactory(); var c = New(f); var phone = Mobile();
        await Post(c, "/Account/Register", new() { ["FullName"] = "Pw User", ["Phone"] = phone, ["Password"] = "Passw0rd!x", ["Consent"] = "true" });
        await Post(c, "/Password", new() { ["current"] = "wrong-one", ["password"] = "Another1!x", ["again"] = "Another1!x" });
        Assert.Equal(HttpStatusCode.Redirect, (await SignIn(New(f), phone, "Passw0rd!x")).StatusCode);
        await Post(c, "/Password", new() { ["current"] = "Passw0rd!x", ["password"] = "Another1!x", ["again"] = "Another1!x" });
        Assert.Equal(HttpStatusCode.Redirect, (await SignIn(New(f), phone, "Another1!x")).StatusCode);

        var admin = await Login(f, "admin@krushimitra.local");
        var id = (await Db(f).Users.IgnoreQueryFilters().SingleAsync(u => u.PhoneNumber == phone)).Id.ToString();
        await Post(admin, "/Admin/Users", "/AdminAccounts/Reset", new() { ["id"] = id, ["password"] = "Fresh1!pass" });
        Assert.Equal(HttpStatusCode.Redirect, (await SignIn(New(f), phone, "Fresh1!pass")).StatusCode);

        var made = Mobile();
        await Post(admin, "/Admin/Users", "/AdminAccounts/Create", new() { ["fullName"] = "Made By Admin", ["phone"] = made, ["kind"] = "Farmer", ["password"] = "Fresh1!pass" });
        Assert.Equal(HttpStatusCode.Redirect, (await SignIn(New(f), made, "Fresh1!pass")).StatusCode);

        // an ordinary user may do neither
        var other = await Kit2.NewFarmer(f);
        var denied = await Post(other, "/Password", "/AdminAccounts/Reset", new() { ["id"] = id, ["password"] = "Hacked1!pass" });
        Assert.NotEqual("/Admin/Users", denied.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.Redirect, (await SignIn(New(f), phone, "Fresh1!pass")).StatusCode);

        await Post(admin, "/Admin/Users", "/AdminAccounts/Backup", new());
        Assert.Contains("KrushiMitra-", await admin.GetStringAsync("/Admin/Users"));
    }

    [Fact] public async Task RemovingASprayReturnsStockAndLedgerAndOthersCannotTouchIt()
    {
        using var f = new AppFactory(); var c = await Kit2.NewFarmer(f); var db = Db(f);
        var master = (await db.CropMasters.FirstAsync()).Id.ToString();
        await Post(c, "/Inventory/Create", new() { ["Name"] = "My Spray", ["Category"] = "AgriProduct", ["Unit"] = "L" });
        var item = await db.InventoryItems.IgnoreQueryFilters().AsNoTracking().SingleAsync(i => i.Name == "My Spray");
        await Post(c, $"/Inventory/StockIn/{item.Id}", "/Inventory/StockIn", new() { ["ItemId"] = item.Id.ToString(), ["Quantity"] = "10", ["UnitCost"] = "100", ["PaidInFull"] = "true" });
        await Post(c, "/Spray/Create", new() { ["CropId"] = master, ["AreaAcres"] = "1", ["InventoryItemId"] = item.Id.ToString(), ["Quantity"] = "4", ["LabourCost"] = "200", ["ClientRequestId"] = Guid.NewGuid().ToString() });
        var spray = await db.SprayRecords.IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.TenantId == item.TenantId);
        Task<decimal> Stock() => db.InventoryItems.IgnoreQueryFilters().Where(i => i.Id == item.Id).Select(i => i.StockQuantity).SingleAsync();
        Assert.Equal(6, await Stock());

        var stranger = await Kit2.NewFarmer(f);
        Assert.Equal(HttpStatusCode.NotFound, (await Post(stranger, "/Password", $"/Records/Delete?kind=spray&id={spray.Id}", new())).StatusCode);
        Assert.Equal(6, await Stock());

        await Post(c, "/Spray", $"/Records/Delete?kind=spray&id={spray.Id}", new());
        Assert.Equal(10, await Stock());
        Assert.False(await db.SprayRecords.IgnoreQueryFilters().AnyAsync(x => x.Id == spray.Id && !x.IsDeleted));
        Assert.False(await db.FinanceTransactions.IgnoreQueryFilters().AnyAsync(x => x.SourceId == spray.Id && !x.IsDeleted));
    }

    [Fact] public async Task RecordsAreCorrectedAndFoundOnlyByTheirOwner()
    {
        using var f = new AppFactory(); var c = await Kit2.NewFarmer(f); var db = Db(f);
        await Post(c, "/Labour/AddWorker", new() { ["Name"] = "Zebra Worker", ["Rate"] = "300", ["WageType"] = "Daily" });
        var w = await db.Workers.IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.Name == "Zebra Worker");
        var edit = $"/Records/Edit?kind=worker&id={w.Id}";
        await Post(c, edit, new() { ["Name"] = "Zebra Changed", ["Rate"] = "350", ["OvertimeRate"] = "0" });
        Assert.Equal(350, (await db.Workers.IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.Id == w.Id)).Rate);
        Assert.Contains("Zebra Changed", await c.GetStringAsync("/Search?q=zebra"));
        var stranger = await Kit2.NewFarmer(f);
        Assert.DoesNotContain("Zebra Changed", await stranger.GetStringAsync("/Search?q=zebra"));
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(edit)).StatusCode);
    }

    [Fact] public async Task CounterBillTakesStockAndCalendarOpens()
    {
        using var f = new AppFactory(); var shop = await Login(f, "shop"); var db = Db(f);
        var shopTenant = (await db.Users.IgnoreQueryFilters().SingleAsync(u => u.Email == "shop@demo.krushimitra.local")).TenantId;
        var product = new ShopProduct { TenantId = shopTenant, Name = "Counter Item", Price = 50, PackSize = 1, PackUnit = "L" };
        db.ShopProducts.Add(product); await db.SaveChangesAsync();
        await Post(shop, "/Shops/Stock", new() { ["id"] = product.Id.ToString(), ["quantity"] = "5" });
        var bill = await Post(shop, "/Shops/Bills", new() { ["q_" + product.Id] = "2" });
        Assert.Contains("100.00", await shop.GetStringAsync(bill.Headers.Location!.OriginalString));
        Task<decimal> Left() => db.ShopStocks.IgnoreQueryFilters().Where(s => s.ShopProductId == product.Id).Select(s => s.Quantity).SingleAsync();
        Assert.Equal(3, await Left());
        await Post(shop, "/Shops/Bills", new() { ["q_" + product.Id] = "9" }); // more than there is
        Assert.Equal(3, await Left());
        Assert.Contains("Counter Item", await shop.GetStringAsync("/Shops/My"));

        var vet = await Login(f, "vet");
        Assert.Contains("class=\"cal\"", await vet.GetStringAsync("/VetCalendar"));
    }

    [Fact] public async Task OnlyBuyerAndSellerReadAnOfferChat()
    {
        using var f = new AppFactory(); var buyer = await Login(f, "trader"); var db = Db(f);
        async Task<Guid> Tenant(string who) => (await db.Users.IgnoreQueryFilters().SingleAsync(u => u.Email == who + "@demo.krushimitra.local")).TenantId;
        var offer = new Offer { TenantId = await Tenant("trader"), SellerTenantId = await Tenant("farmer"), ListingId = Guid.NewGuid(), PricePerKg = 10, QuantityKg = 5, BuyerName = "Trader" };
        db.Offers.Add(offer); await db.SaveChangesAsync();
        await Post(buyer, $"/Trade/Chat/{offer.Id}", new() { ["text"] = "Is it ready?" });
        var seller = await Login(f, "farmer");
        Assert.Contains("Is it ready?", await seller.GetStringAsync($"/Trade/Chat/{offer.Id}"));
        var stranger = await Kit2.NewFarmer(f);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/Trade/Chat/{offer.Id}")).StatusCode);
    }
}
