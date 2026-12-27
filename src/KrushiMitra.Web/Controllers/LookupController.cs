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

public record Hit(string Group, string Title, string? Detail, string Url);

/// <summary>One box for everything of one's own. Only modules the user may see are searched; the tenant filter keeps others' rows out.</summary>
[Authorize]
public class SearchController(AppDbContext db, ICurrentUser me) : Controller
{
    public async Task<IActionResult> Index(string? q)
    {
        var hits = new List<Hit>(); q = q?.Trim() ?? ""; ViewBag.Q = q;
        if (q.Length < 2) return View(hits);
        if (q.Length > 60) q = q[..60];
        var low = q.ToLower();
        bool May(string module) => me.HasPermission(module, "View");
        if (May(Modules.Farms)) hits.AddRange((await db.Farms.Where(x => x.Name.ToLower().Contains(low) || (x.Village != null && x.Village.ToLower().Contains(low))).Take(20).ToListAsync()).Select(x => new Hit("Nav.Farms", x.Name, x.Village, "/Farms")));
        if (May(Modules.Crops)) hits.AddRange((await db.Crops.Include(x => x.CropMaster).Where(x => x.CropMaster!.NameMr.Contains(q) || x.CropMaster.NameHi.Contains(q) || x.CropMaster.NameEn.ToLower().Contains(low) || (x.Variety != null && x.Variety.ToLower().Contains(low))).Take(20).ToListAsync()).Select(x => new Hit("Nav.Crops", x.CropMaster.Local(), x.Variety, "/Crops")));
        if (May(Modules2.Khata)) hits.AddRange((await db.KhataParties.Where(x => x.Name.ToLower().Contains(low) || (x.Phone != null && x.Phone.Contains(q))).Take(20).ToListAsync()).Select(x => new Hit("Nav.Khata", x.Name, x.Phone, $"/Khata/Party/{x.Id}")));
        if (May(Modules.Inventory)) hits.AddRange((await db.InventoryItems.Where(x => x.Name.ToLower().Contains(low)).Take(20).ToListAsync()).Select(x => new Hit("Nav.Inventory", x.Name, x.Manufacturer, "/Inventory")));
        if (May(Modules.Labour)) hits.AddRange((await db.Workers.Where(x => x.Name.ToLower().Contains(low) || (x.Phone != null && x.Phone.Contains(q))).Take(20).ToListAsync()).Select(x => new Hit("Nav.Labour", x.Name, x.Phone, "/Labour")));
        if (May(Modules.Diary)) hits.AddRange((await db.DiaryEntries.Where(x => x.Notes != null && x.Notes.ToLower().Contains(low)).OrderByDescending(x => x.Date).Take(20).ToListAsync()).Select(x => new Hit("Nav.Diary", x.Notes!, x.Date.ToString("dd-MM-yyyy"), "/Diary")));
        if (May(Modules.Sales)) hits.AddRange((await db.SaleRecords.Where(x => (x.BuyerName != null && x.BuyerName.ToLower().Contains(low)) || x.InvoiceNumber.ToLower().Contains(low)).Take(20).ToListAsync()).Select(x => new Hit("Nav.Sales", x.BuyerName ?? x.InvoiceNumber, x.InvoiceNumber, "/Sales")));
        if (me.HasPermission(Modules2.Dairy, "Manage")) hits.AddRange((await db.DairyMembers.Where(x => x.Name.ToLower().Contains(low) || (x.Phone != null && x.Phone.Contains(q))).Take(20).ToListAsync()).Select(x => new Hit("Dy.Members", x.Code + " · " + x.Name, x.Phone, $"/Dairy/Member/{x.Id}")));
        if (me.HasPermission(Modules2.Shops, "Manage")) hits.AddRange((await db.ShopProducts.Where(x => x.Name.ToLower().Contains(low)).Take(20).ToListAsync()).Select(x => new Hit("Product", x.Name, x.Manufacturer, "/Shops/My")));
        return View(hits);
    }
}

public record CalendarDay(DateTime Date, List<(string Text, string Url)> Items);
public record CalendarPage(DateTime Month, List<CalendarDay> Days);

/// <summary>The vet's month: visits asked for or accepted, and follow-ups not yet done.</summary>
[Authorize, HasPermission(Modules2.Vets, "Manage")]
public class VetCalendarController(AppDbContext db, ICurrentUser me) : Controller
{
    public async Task<IActionResult> Index(string? month)
    {
        var first = DateTime.TryParseExact(month, "yyyy-MM", null, System.Globalization.DateTimeStyles.None, out var m) && m.Year is > 2000 and < 2100 ? m : new DateTime(IndiaTime.Now.Year, IndiaTime.Now.Month, 1);
        var next = first.AddMonths(1);
        var visits = await db.VetVisits.IgnoreQueryFilters().AsNoTracking().Where(v => !v.IsDeleted && v.VetTenantId == me.TenantId && v.PreferredDate >= first && v.PreferredDate < next && v.Status != VisitStatus.Rejected && v.Status != VisitStatus.Cancelled).ToListAsync();
        var due = await db.VetFollowUps.AsNoTracking().Where(f => !f.Done && f.Date >= first && f.Date < next).ToListAsync();
        var days = Enumerable.Range(0, (next - first).Days).Select(i => first.AddDays(i)).Select(d => new CalendarDay(d,
            visits.Where(v => v.PreferredDate.Date == d).Select(v => ("🩺 " + v.FarmerName, "/Visits/Inbox"))
                .Concat(due.Where(f => f.Date.Date == d).Select(f => ("💉 " + f.FarmerName + " · " + f.Purpose, "/VetCare/FollowUps"))).ToList())).ToList();
        return View(new CalendarPage(first, days));
    }
}
