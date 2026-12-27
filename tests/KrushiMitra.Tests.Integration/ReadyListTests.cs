using KrushiMitra.Persistence;
using KrushiMitra.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class ReadyListTests
{
    /// <summary>A brand new farmer can record work at once, from ready choices, without setting anything up first.</summary>
    [Fact] public async Task NewFarmerUsesReadyCropAndProductStraightAway()
    {
        using var f = new AppFactory(); var c = New(f);
        var email = $"r{Guid.NewGuid():N}@t.local";
        await Post(c, "/Account/Register", new() { ["FullName"] = "Ready Farmer", ["Email"] = email, ["Phone"] = Mobile(), ["Password"] = "Passw0rd!x", ["Consent"] = "true", ["AccountType"] = "Farmer" });
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tenant = (await db.Users.IgnoreQueryFilters().SingleAsync(u => u.Email == email)).TenantId;
        var master = await db.CropMasters.FirstAsync();
        var product = ReadyLists.Products(Domain.Common.InventoryCategory.AgriProduct)[0];
        var form = await c.GetStringAsync("/Spray/Create");
        Assert.Contains(master.Id.ToString(), form); Assert.Contains(product, form);

        for (var i = 0; i < 2; i++)
            await Post(c, "/Spray/Create", new() { ["CropId"] = master.Id.ToString(), ["SprayDate"] = DateTime.Today.ToString("yyyy-MM-dd"), ["AreaAcres"] = "1", ["InventoryItemId"] = ReadyLists.ProductId(product).ToString(), ["Quantity"] = "2", ["ClientRequestId"] = Guid.NewGuid().ToString() });

        Assert.Equal(1, await db.Crops.IgnoreQueryFilters().CountAsync(x => x.TenantId == tenant));
        Assert.Equal(1, await db.InventoryItems.IgnoreQueryFilters().CountAsync(x => x.TenantId == tenant));
        Assert.Equal(2, await db.SprayRecords.IgnoreQueryFilters().CountAsync(x => x.TenantId == tenant));
        Assert.Equal(0, await db.StockMovements.IgnoreQueryFilters().CountAsync(x => x.TenantId == tenant));
    }
}
