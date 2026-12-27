using System.ComponentModel.DataAnnotations;
using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public class ShopVm { [Required, StringLength(120)] public string Name { get; set; } = ""; public string? Village { get; set; } public string? Taluka { get; set; } public string? District { get; set; } public string? Phone { get; set; } public string? LicenseNo { get; set; } public bool Delivery { get; set; } public bool Pickup { get; set; } = true; }
public class ProductVm { [Required, StringLength(150)] public string Name { get; set; } = ""; public string? Manufacturer { get; set; } public string? ActiveIngredient { get; set; } public string? Category { get; set; } public string? Formulation { get; set; } [Range(0.001, 1e6)] public decimal PackSize { get; set; } = 1; [Required] public string PackUnit { get; set; } = "ml"; [Range(0, 1e7)] public decimal Mrp { get; set; } [Range(0.01, 1e7)] public decimal Price { get; set; } [Range(0, 1e5)] public decimal DeliveryCharge { get; set; } public bool InStock { get; set; } = true; public bool IsRegulated { get; set; } }
public record Quote(ShopProduct P, ShopProfile? Shop, decimal PerBaseUnit, decimal Total, decimal Saving);

public static class PriceMath
{
    public static decimal Factor(string unit) => unit.ToLowerInvariant() switch { "kg" => 1000m, "l" or "ltr" or "litre" => 1000m, _ => 1m };
    public static decimal PerBaseUnit(decimal price, decimal packSize, string unit) { var qty = packSize * Factor(unit); return qty <= 0 ? 0 : Math.Round(price / qty, 4); }
}

[Authorize]
public class ShopsController(AppDbContext db, ICurrentUser me) : TenantController(db, me)
{
    [HasPermission(Modules2.Shops, "View")]
    public async Task<IActionResult> Index(string? q, string? district)
    {
        var products = Db.ShopProducts.IgnoreQueryFilters().AsNoTracking().Where(p => !p.IsDeleted);
        if (!string.IsNullOrWhiteSpace(q)) products = products.Where(p => p.Name.Contains(q) || (p.Manufacturer != null && p.Manufacturer.Contains(q)) || (p.ActiveIngredient != null && p.ActiveIngredient.Contains(q)) || (p.Category != null && p.Category.Contains(q)) || (p.Formulation != null && p.Formulation.Contains(q)));
        var list = await products.Take(300).ToListAsync();
        var shops = await Db.ShopProfiles.IgnoreQueryFilters().AsNoTracking().Where(s => !s.IsDeleted && s.IsVerified).ToDictionaryAsync(s => s.TenantId);
        var quotes = list.Where(p => shops.ContainsKey(p.TenantId) && (string.IsNullOrWhiteSpace(district) || shops[p.TenantId].District == district))
            .Select(p => (p, s: shops[p.TenantId])).Select(x => new { x.p, x.s, Total = x.p.Price + x.p.DeliveryCharge }).ToList();
        var max = quotes.Count == 0 ? 0 : quotes.Max(x => x.Total);
        ViewBag.Q = q; ViewBag.District = district;
        return View(quotes.OrderBy(x => x.Total).Select(x => new Quote(x.p, x.s, PriceMath.PerBaseUnit(x.p.Price, x.p.PackSize, x.p.PackUnit), x.Total, max - x.Total)).ToList());
    }

    [HasPermission(Modules2.Shops, "View")]
    public async Task<IActionResult> History(Guid id)
    {
        var p = await Db.ShopProducts.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted); if (p == null) return NotFound();
        ViewBag.Product = p; return View(await Db.PriceHistories.IgnoreQueryFilters().AsNoTracking().Where(h => h.ShopProductId == id && !h.IsDeleted).OrderBy(h => h.CreatedAtUtc).ToListAsync());
    }

    // ---- shop owner ----
    [HasPermission(Modules2.Shops, "Manage")]
    public async Task<IActionResult> My() { ViewBag.Shop = await Db.ShopProfiles.AsNoTracking().FirstOrDefaultAsync(); ViewBag.Orders = await Db.ShopOrders.IgnoreQueryFilters().AsNoTracking().Where(o => !o.IsDeleted && o.ShopTenantId == Me.TenantId).OrderByDescending(o => o.CreatedAtUtc).ToListAsync(); return View(await Db.ShopProducts.AsNoTracking().OrderBy(p => p.Name).ToListAsync()); }

    [HasPermission(Modules2.Shops, "Manage")]
    public async Task<IActionResult> Profile() { var s = await Db.ShopProfiles.AsNoTracking().FirstOrDefaultAsync(); return View(s == null ? new ShopVm() : new ShopVm { Name = s.Name, Village = s.Village, Taluka = s.Taluka, District = s.District, Phone = s.Phone, LicenseNo = s.LicenseNo, Delivery = s.Delivery, Pickup = s.Pickup }); }

    [HttpPost, HasPermission(Modules2.Shops, "Manage")]
    public async Task<IActionResult> Profile(ShopVm m)
    {
        if (!ModelState.IsValid) return View(m);
        var s = await Db.ShopProfiles.FirstOrDefaultAsync();
        if (s == null) { s = new ShopProfile(); Db.ShopProfiles.Add(s); }
        if (s.LicenseNo != m.LicenseNo) s.IsVerified = false; // any change to licence details requires re-verification by an admin
        s.Name = m.Name; s.Village = m.Village; s.Taluka = m.Taluka; s.District = m.District; s.Phone = m.Phone; s.LicenseNo = m.LicenseNo; s.Delivery = m.Delivery; s.Pickup = m.Pickup;
        await Db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(My));
    }

    [HasPermission(Modules2.Shops, "Manage")] public IActionResult AddProduct() => View("Product", new ProductVm());

    [HttpPost, HasPermission(Modules2.Shops, "Manage")]
    public async Task<IActionResult> AddProduct(ProductVm m)
    {
        var shop = await Db.ShopProfiles.AsNoTracking().FirstOrDefaultAsync();
        if (shop == null) ModelState.AddModelError("", "Create your shop profile first");
        else if (m.IsRegulated && (!shop.IsVerified || string.IsNullOrWhiteSpace(shop.LicenseNo))) ModelState.AddModelError(nameof(m.IsRegulated), "Regulated products (e.g. pesticides) can only be listed by a verified shop with a licence number");
        if (m.Price > m.Mrp && m.Mrp > 0) ModelState.AddModelError(nameof(m.Price), "Price cannot exceed MRP");
        if (!ModelState.IsValid) return View("Product", m);
        var p = new ShopProduct { Name = m.Name, Manufacturer = m.Manufacturer, ActiveIngredient = m.ActiveIngredient, Category = m.Category, Formulation = m.Formulation, PackSize = m.PackSize, PackUnit = m.PackUnit, Mrp = m.Mrp, Price = m.Price, DeliveryCharge = m.DeliveryCharge, InStock = m.InStock, IsRegulated = m.IsRegulated };
        Db.ShopProducts.Add(p); Db.PriceHistories.Add(new PriceHistory { ShopProductId = p.Id, Price = m.Price });
        await Db.SaveChangesAsync(); return RedirectToAction(nameof(My));
    }

    [HttpPost, HasPermission(Modules2.Shops, "Manage")]
    public async Task<IActionResult> UpdatePrice(Guid id, decimal price, bool inStock)
    {
        var p = await Db.ShopProducts.FirstOrDefaultAsync(x => x.Id == id); if (p == null) return NotFound();
        if (price <= 0 || price > 1e7m || (p.Mrp > 0 && price > p.Mrp)) return BadRequest();
        if (price != p.Price) Db.PriceHistories.Add(new PriceHistory { ShopProductId = id, Price = price });
        p.Price = price; p.InStock = inStock; p.PriceUpdatedUtc = DateTime.UtcNow; await Db.SaveChangesAsync(); return RedirectToAction(nameof(My));
    }

    // ---- ordering ----
    [HttpPost, HasPermission(Modules2.Shops, "Add")]
    public async Task<IActionResult> Order(Guid productId, decimal quantity, bool delivery)
    {
        var p = await Db.ShopProducts.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == productId && !x.IsDeleted && x.InStock); if (p == null || quantity <= 0 || quantity > 10000) return BadRequest();
        var shop = await Db.ShopProfiles.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TenantId == p.TenantId && !s.IsDeleted);
        if (shop == null || !shop.IsVerified) return BadRequest("Shop is not verified");
        if (p.IsRegulated && string.IsNullOrWhiteSpace(shop.LicenseNo)) return BadRequest("Regulated product requires a licensed seller");
        if (delivery && !shop.Delivery) return BadRequest("This shop does not deliver");
        Db.ShopOrders.Add(new ShopOrder { ProductId = p.Id, ShopTenantId = p.TenantId, ProductName = p.Name, ShopName = shop.Name, BuyerName = Actor, Quantity = quantity, UnitPrice = p.Price, Delivery = delivery });
        await Db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Orders));
    }

    [HasPermission(Modules2.Shops, "View")] public async Task<IActionResult> Orders() => View(await Db.ShopOrders.AsNoTracking().OrderByDescending(o => o.CreatedAtUtc).ToListAsync());

    [HttpPost, HasPermission(Modules2.Shops, "Manage")]
    public async Task<IActionResult> SetOrderStatus(Guid id, OrderStatus status)
    {
        var o = await Db.ShopOrders.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && x.ShopTenantId == Me.TenantId); if (o == null) return NotFound();
        if (status is not (OrderStatus.Confirmed or OrderStatus.Dispatched or OrderStatus.Delivered or OrderStatus.Cancelled)) return BadRequest();
        o.Status = status; await Db.SaveChangesAsync(); return RedirectToAction(nameof(My));
    }
}
