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

public abstract class TenantController(AppDbContext db, ICurrentUser me) : Controller
{
    protected AppDbContext Db => db; protected ICurrentUser Me => me;
    protected string Actor => User.FindFirst("name_full")?.Value ?? "User";
}

public class ListingVm { [Required, StringLength(80)] public string Crop { get; set; } = ""; public string? Variety { get; set; } [Range(1, 1e9)] public decimal QuantityKg { get; set; } public string? Grade { get; set; } [Range(0.01, 1e6)] public decimal ExpectedPricePerKg { get; set; } public DateTime? HarvestDate { get; set; } public string? Village { get; set; } public string? District { get; set; } public string? Delivery { get; set; } public string? Description { get; set; } }
public class OfferVm { public Guid ListingId { get; set; } [Range(0.01, 1e6)] public decimal PricePerKg { get; set; } [Range(1, 1e9)] public decimal QuantityKg { get; set; } [StringLength(500)] public string? Message { get; set; } }
public class OrdersVm { public List<MarketOrder> Buying { get; set; } = new(); public List<MarketOrder> Selling { get; set; } = new(); public Dictionary<Guid, string> Phones { get; set; } = new(); }

/// <summary>Farmer-to-trader marketplace. Listings are public to signed-in marketplace users; offers/orders are visible only to the two parties.</summary>
[Authorize]
public class MarketplaceController(AppDbContext db, ICurrentUser me, Microsoft.AspNetCore.Identity.UserManager<AppUser> users) : TenantController(db, me)
{
    [HasPermission(Modules2.Marketplace, "View")]
    public async Task<IActionResult> Index(string? q, string? district)
    {
        var query = Db.ProduceListings.IgnoreQueryFilters().AsNoTracking().Where(l => !l.IsDeleted && l.Status == ListingStatus.Active && l.QuantityKg > 0);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(l => l.Crop.Contains(q));
        if (!string.IsNullOrWhiteSpace(district)) query = query.Where(l => l.District == district);
        var list = await query.OrderByDescending(l => l.CreatedAtUtc).Take(200).ToListAsync();
        var ratings = (await Db.Reviews.IgnoreQueryFilters().AsNoTracking().Where(r => r.TargetKind == "Seller").ToListAsync()).GroupBy(r => r.TargetTenantId).ToDictionary(g => g.Key, g => g.Average(r => r.Rating));
        ViewBag.Ratings = ratings; ViewBag.Q = q; ViewBag.District = district; return View(list);
    }

    [HasPermission(Modules2.Marketplace, "Add")] public IActionResult Create() => View(new ListingVm());

    [HttpPost, HasPermission(Modules2.Marketplace, "Add")]
    public async Task<IActionResult> Create(ListingVm m)
    {
        if (!ModelState.IsValid) return View(m);
        Db.ProduceListings.Add(new ProduceListing { Crop = m.Crop, Variety = m.Variety, QuantityKg = m.QuantityKg, Grade = m.Grade, ExpectedPricePerKg = m.ExpectedPricePerKg, HarvestDate = m.HarvestDate, Village = m.Village, District = m.District, Delivery = m.Delivery, Description = m.Description, SellerName = Actor });
        await Db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Mine));
    }

    [HasPermission(Modules2.Marketplace, "View")] public async Task<IActionResult> Mine() => View(await Db.ProduceListings.AsNoTracking().OrderByDescending(l => l.CreatedAtUtc).ToListAsync());

    [HttpPost, HasPermission(Modules2.Marketplace, "Edit")]
    public async Task<IActionResult> Close(Guid id) { var l = await Db.ProduceListings.FirstOrDefaultAsync(x => x.Id == id); if (l == null) return NotFound(); l.Status = ListingStatus.Closed; await Db.SaveChangesAsync(); return RedirectToAction(nameof(Mine)); }

    [HasPermission(Modules2.Marketplace, "Add")]
    public async Task<IActionResult> MakeOffer(Guid id)
    {
        var l = await Db.ProduceListings.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && x.Status == ListingStatus.Active); if (l == null) return NotFound();
        if (l.TenantId == Me.TenantId) return BadRequest(); ViewBag.Listing = l; return View(new OfferVm { ListingId = id, PricePerKg = l.ExpectedPricePerKg, QuantityKg = l.QuantityKg });
    }

    [HttpPost, HasPermission(Modules2.Marketplace, "Add")]
    public async Task<IActionResult> MakeOffer(OfferVm m)
    {
        var l = await Db.ProduceListings.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == m.ListingId && !x.IsDeleted && x.Status == ListingStatus.Active); if (l == null) return NotFound();
        if (l.TenantId == Me.TenantId) return BadRequest("Cannot offer on your own listing");
        if (m.QuantityKg > l.QuantityKg) ModelState.AddModelError(nameof(m.QuantityKg), "Quantity exceeds what is available");
        if (!ModelState.IsValid) { ViewBag.Listing = l; return View(m); }
        Db.Offers.Add(new Offer { ListingId = l.Id, SellerTenantId = l.TenantId, PricePerKg = m.PricePerKg, QuantityKg = m.QuantityKg, Message = m.Message, BuyerName = Actor });
        await Db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Orders));
    }

    [HasPermission(Modules2.Marketplace, "View")]
    public async Task<IActionResult> Offers()
    {
        ViewBag.Received = await Db.Offers.IgnoreQueryFilters().AsNoTracking().Where(o => !o.IsDeleted && o.SellerTenantId == Me.TenantId).OrderByDescending(o => o.CreatedAtUtc).ToListAsync();
        ViewBag.Listings = await Db.ProduceListings.AsNoTracking().ToDictionaryAsync(l => l.Id, l => l.Crop);
        return View(await Db.Offers.AsNoTracking().OrderByDescending(o => o.CreatedAtUtc).ToListAsync());
    }

    [HttpPost, HasPermission(Modules2.Marketplace, "Edit")]
    public async Task<IActionResult> Respond(Guid id, bool accept)
    {
        var o = await Db.Offers.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && x.SellerTenantId == Me.TenantId); if (o == null) return NotFound();
        if (o.Status != OfferStatus.Pending) return BadRequest();
        if (!accept) { o.Status = OfferStatus.Rejected; await Db.SaveChangesAsync(); return RedirectToAction(nameof(Offers)); }
        var l = await Db.ProduceListings.FirstOrDefaultAsync(x => x.Id == o.ListingId); if (l == null || l.Status != ListingStatus.Active || l.QuantityKg < o.QuantityKg) return BadRequest("Listing no longer has that quantity");
        o.Status = OfferStatus.Accepted; l.QuantityKg -= o.QuantityKg; if (l.QuantityKg <= 0) l.Status = ListingStatus.Sold;
        Db.MarketOrders.Add(new MarketOrder { TenantId = o.TenantId, ListingId = l.Id, SellerTenantId = Me.TenantId, OfferId = o.Id, QuantityKg = o.QuantityKg, PricePerKg = o.PricePerKg, Status = OrderStatus.Confirmed, Crop = l.Crop, BuyerName = o.BuyerName, SellerName = l.SellerName });
        await Db.SaveChangesAsync(); return RedirectToAction(nameof(Orders));
    }

    [HttpPost, HasPermission(Modules2.Marketplace, "Edit")]
    public async Task<IActionResult> Withdraw(Guid id) { var o = await Db.Offers.FirstOrDefaultAsync(x => x.Id == id); if (o == null || o.Status != OfferStatus.Pending) return NotFound(); o.Status = OfferStatus.Withdrawn; await Db.SaveChangesAsync(); return RedirectToAction(nameof(Offers)); }

    [HasPermission(Modules2.Marketplace, "View")]
    public async Task<IActionResult> Orders()
    {
        var vm = new OrdersVm { Buying = await Db.MarketOrders.AsNoTracking().OrderByDescending(o => o.CreatedAtUtc).ToListAsync(), Selling = await Db.MarketOrders.IgnoreQueryFilters().AsNoTracking().Where(o => !o.IsDeleted && o.SellerTenantId == Me.TenantId).OrderByDescending(o => o.CreatedAtUtc).ToListAsync() };
        // contact details only once an order is confirmed (consent via acceptance)
        foreach (var o in vm.Buying.Where(o => o.Status != OrderStatus.Pending && o.Status != OrderStatus.Cancelled))
            vm.Phones[o.Id] = (await users.Users.FirstOrDefaultAsync(u => u.TenantId == o.SellerTenantId))?.PhoneNumber ?? "";
        foreach (var o in vm.Selling.Where(o => o.Status != OrderStatus.Pending && o.Status != OrderStatus.Cancelled))
            vm.Phones[o.Id] = (await users.Users.FirstOrDefaultAsync(u => u.TenantId == o.TenantId))?.PhoneNumber ?? "";
        return View(vm);
    }

    [HttpPost, HasPermission(Modules2.Marketplace, "Edit")]
    public async Task<IActionResult> SetStatus(Guid id, OrderStatus status, string? note)
    {
        var o = await Db.MarketOrders.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && (x.TenantId == Me.TenantId || x.SellerTenantId == Me.TenantId)); if (o == null) return NotFound();
        var isSeller = o.SellerTenantId == Me.TenantId;
        var allowed = (isSeller, o.Status, status) switch
        {
            (true, OrderStatus.Confirmed, OrderStatus.Dispatched) => true,
            (false, OrderStatus.Dispatched, OrderStatus.Delivered) => true,
            (_, OrderStatus.Pending or OrderStatus.Confirmed, OrderStatus.Cancelled) => true,
            (_, OrderStatus.Dispatched or OrderStatus.Delivered, OrderStatus.Disputed) => !string.IsNullOrWhiteSpace(note),
            _ => false
        };
        if (!allowed) return BadRequest();
        o.Status = status; if (status == OrderStatus.Disputed) o.DisputeNote = (note ?? "").Trim()[..Math.Min(500, note!.Trim().Length)];
        await Db.SaveChangesAsync(); return RedirectToAction(nameof(Orders));
    }

    [HttpPost, HasPermission(Modules2.Marketplace, "Edit")]
    public async Task<IActionResult> Pay(Guid id, decimal amount)
    {
        var o = await Db.MarketOrders.FirstOrDefaultAsync(x => x.Id == id); if (o == null) return NotFound(); // buyer only (tenant filter)
        if (amount <= 0 || o.PaidAmount + amount > o.Total) return BadRequest();
        o.PaidAmount += amount; await Db.SaveChangesAsync(); return RedirectToAction(nameof(Orders));
    }
}
