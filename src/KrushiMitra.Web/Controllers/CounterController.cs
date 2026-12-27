using System.Globalization;
using System.Text;
using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public record CounterPage(List<ShopProduct> Products, Dictionary<Guid, decimal> Stock);

/// <summary>A shop's stock and the bills it makes at the counter. All rows are the shop's own (tenant filter).</summary>
[Authorize, HasPermission(Modules2.Shops, "Manage"), Route("Shops")]
public class ShopCounterController(AppDbContext db) : Controller
{
    async Task<CounterPage> PageAsync() => new(await db.ShopProducts.AsNoTracking().OrderBy(p => p.Name).ToListAsync(),
        await db.ShopStocks.AsNoTracking().ToDictionaryAsync(s => s.ShopProductId, s => s.Quantity));

    static bool Number(string? text, out decimal value) => decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out value) && value >= 0 && value <= 1_000_000;

    [HttpGet("Stock")] public async Task<IActionResult> Stock() => View("~/Views/Shops/Stock.cshtml", await PageAsync());

    [HttpPost("Stock")]
    public async Task<IActionResult> SaveStock(Guid id, string quantity)
    {
        if (!await db.ShopProducts.AnyAsync(p => p.Id == id)) return NotFound();
        if (!Number(quantity, out var q)) { TempData["Err"] = "Val.Invalid"; return RedirectToAction(nameof(Stock)); }
        var row = await db.ShopStocks.FirstOrDefaultAsync(s => s.ShopProductId == id);
        if (row == null) db.ShopStocks.Add(row = new ShopStock { ShopProductId = id });
        row.Quantity = q; await db.SaveChangesAsync();
        TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Stock));
    }

    [HttpGet("Bills")]
    public async Task<IActionResult> Bills()
    {
        ViewBag.Page = await PageAsync();
        return View("~/Views/Shops/Bills.cshtml", await db.ShopBills.AsNoTracking().OrderByDescending(b => b.CreatedAtUtc).ToListAsync());
    }

    [HttpPost("Bills")]
    public async Task<IActionResult> MakeBill(string? customerName, string? customerPhone)
    {
        var lines = new StringBuilder(); decimal total = 0;
        var stock = await db.ShopStocks.ToDictionaryAsync(s => s.ShopProductId);
        foreach (var p in await db.ShopProducts.AsNoTracking().OrderBy(x => x.Name).ToListAsync())
        {
            if (!Number(Request.Form["q_" + p.Id], out var q) || q == 0) continue;
            // stock is counted only for products whose stock the shop has entered
            if (stock.TryGetValue(p.Id, out var have))
            {
                if (have.Quantity < q) { TempData["Err"] = "Spray.StockShort"; return RedirectToAction(nameof(Bills)); }
                have.Quantity -= q;
            }
            lines.Append($"{p.Name} {p.PackSize.ToString("0.##", CultureInfo.InvariantCulture)}{p.PackUnit} × {q.ToString("0.##", CultureInfo.InvariantCulture)} @ ₹{p.Price.ToString("0.##", CultureInfo.InvariantCulture)}\n");
            total += p.Price * q;
        }
        if (total <= 0) { TempData["Err"] = "Sc.Empty"; return RedirectToAction(nameof(Bills)); }
        var bill = new ShopBill { Number = $"SB-{IndiaTime.Now:yyyyMM}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}", CustomerName = customerName?.Trim(), CustomerPhone = customerPhone?.Trim(), Lines = lines.ToString(), Total = total };
        db.ShopBills.Add(bill); await db.SaveChangesAsync();
        return RedirectToAction(nameof(Bill), new { id = bill.Id });
    }

    [HttpGet("Bill/{id:guid}")]
    public async Task<IActionResult> Bill(Guid id)
    {
        var bill = await db.ShopBills.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id); if (bill == null) return NotFound();
        ViewBag.Shop = await db.ShopProfiles.AsNoTracking().Select(s => s.Name).FirstOrDefaultAsync();
        return View("~/Views/Shops/Bill.cshtml", bill);
    }
}

public record ChatPage(Offer Offer, string Crop, List<TradeMessage> Messages, Guid Mine);

/// <summary>Buyer and seller talk about one offer.</summary>
[Authorize, HasPermission(Modules2.Marketplace, "View")]
public class TradeController(AppDbContext db, ICurrentUser me, VisitNotifier notify) : Controller
{
    Task<Offer?> MineAsync(Guid id) => db.Offers.IgnoreQueryFilters().AsNoTracking()
        .FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted && (o.TenantId == me.TenantId || o.SellerTenantId == me.TenantId));

    [HttpGet]
    public async Task<IActionResult> Chat(Guid id)
    {
        var offer = await MineAsync(id); if (offer == null) return NotFound();
        var crop = await db.ProduceListings.IgnoreQueryFilters().Where(l => l.Id == offer.ListingId).Select(l => l.Crop).FirstOrDefaultAsync() ?? "";
        return View(new ChatPage(offer, crop, await db.TradeMessages.AsNoTracking().Where(m => m.OfferId == id).OrderBy(m => m.CreatedAtUtc).ToListAsync(), me.TenantId));
    }

    [HttpPost]
    public async Task<IActionResult> Chat(Guid id, string? text)
    {
        var offer = await MineAsync(id); if (offer == null) return NotFound();
        if (text?.Trim() is { Length: > 0 } words)
        {
            words = words[..Math.Min(words.Length, 500)];
            var name = User.FindFirst("name_full")?.Value ?? "";
            var message = new TradeMessage { OfferId = id, FromTenantId = me.TenantId, FromName = name, Text = words };
            db.TradeMessages.Add(message); await db.SaveChangesAsync();
            await notify.NotifyAsync(offer.TenantId == me.TenantId ? offer.SellerTenantId : offer.TenantId, $"trade:{message.Id}", "Tc.New", $"{name}: {words}");
        }
        return RedirectToAction(nameof(Chat), new { id });
    }
}
