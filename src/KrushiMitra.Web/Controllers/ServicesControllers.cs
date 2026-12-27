using KrushiMitra.Web.Services;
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

// ================= Equipment =================
public class EquipVm { public EquipmentKind Kind { get; set; } [Required, StringLength(120)] public string Title { get; set; } = ""; public string? ServiceArea { get; set; } [Range(0, 1e6)] public decimal RatePerHour { get; set; } [Range(0, 1e7)] public decimal RatePerDay { get; set; } public string? Description { get; set; } public bool IsRegulated { get; set; } }
public class BookVm { public Guid ListingId { get; set; } public DateTime Start { get; set; } = DateTime.Today.AddDays(1).AddHours(8); public DateTime End { get; set; } = DateTime.Today.AddDays(1).AddHours(12); [StringLength(300)] public string? Address { get; set; } }

public static class BookingMath
{
    public static decimal Amount(DateTime start, DateTime end, decimal perHour, decimal perDay)
    {
        var span = end - start; if (span <= TimeSpan.Zero) return 0;
        if (span.TotalHours >= 24 && perDay > 0) return (decimal)Math.Ceiling(span.TotalDays) * perDay;
        return (decimal)Math.Ceiling(span.TotalHours) * perHour;
    }
    public static bool Overlaps(DateTime aStart, DateTime aEnd, DateTime bStart, DateTime bEnd) => aStart < bEnd && bStart < aEnd;
}

[Authorize]
public class EquipmentController(AppDbContext db, ICurrentUser me) : TenantController(db, me)
{
    [HasPermission(Modules2.Equipment, "View")]
    public async Task<IActionResult> Index(EquipmentKind? kind, string? area)
    {
        var q = Db.EquipmentListings.IgnoreQueryFilters().AsNoTracking().Where(l => !l.IsDeleted && l.IsActive);
        if (kind != null) q = q.Where(l => l.Kind == kind); if (!string.IsNullOrWhiteSpace(area)) q = q.Where(l => l.ServiceArea != null && l.ServiceArea.Contains(area));
        var list = await q.OrderBy(l => l.Title).Take(200).ToListAsync(); var ids = list.Select(l => l.Id).ToList();
        ViewBag.Busy = (await Db.EquipBookings.IgnoreQueryFilters().AsNoTracking().Where(b => !b.IsDeleted && ids.Contains(b.ListingId) && b.Status == BookingStatus.Confirmed && b.End > DateTime.Now).OrderBy(b => b.Start).ToListAsync()).GroupBy(b => b.ListingId).ToDictionary(g => g.Key, g => g.ToList());
        ViewBag.Kind = kind; ViewBag.Area = area; return View(list);
    }

    [HasPermission(Modules2.Equipment, "Manage")] public async Task<IActionResult> My() { ViewBag.Requests = await Db.EquipBookings.IgnoreQueryFilters().AsNoTracking().Where(b => !b.IsDeleted && b.ProviderTenantId == Me.TenantId).OrderByDescending(b => b.Start).ToListAsync(); return View(await Db.EquipmentListings.AsNoTracking().ToListAsync()); }
    [HasPermission(Modules2.Equipment, "Manage")] public IActionResult Add() => View(new EquipVm());
    [HttpPost, HasPermission(Modules2.Equipment, "Manage")]
    public async Task<IActionResult> Add(EquipVm m)
    {
        if (m.RatePerHour <= 0 && m.RatePerDay <= 0) ModelState.AddModelError(nameof(m.RatePerHour), "Enter an hourly or daily rate");
        if (!ModelState.IsValid) return View(m);
        Db.EquipmentListings.Add(new EquipmentListing { Kind = m.Kind, Title = m.Title, ServiceArea = m.ServiceArea, RatePerHour = m.RatePerHour, RatePerDay = m.RatePerDay, Description = m.Description, IsRegulated = m.IsRegulated || m.Kind == EquipmentKind.Drone, ProviderName = Actor });
        await Db.SaveChangesAsync(); return RedirectToAction(nameof(My));
    }

    [HasPermission(Modules2.Equipment, "Add")]
    public async Task<IActionResult> Book(Guid id) { var l = await Db.EquipmentListings.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && x.IsActive); if (l == null) return NotFound(); ViewBag.Listing = l; return View(new BookVm { ListingId = id }); }

    [HttpPost, HasPermission(Modules2.Equipment, "Add")]
    public async Task<IActionResult> Book(BookVm m)
    {
        var l = await Db.EquipmentListings.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == m.ListingId && !x.IsDeleted && x.IsActive); if (l == null) return NotFound();
        if (l.TenantId == Me.TenantId) ModelState.AddModelError("", "You cannot book your own equipment");
        if (m.End <= m.Start) ModelState.AddModelError(nameof(m.End), "End must be after start");
        if (m.Start < DateTime.Now.AddMinutes(-5)) ModelState.AddModelError(nameof(m.Start), "Start must be in the future");
        if (ModelState.IsValid && await Conflicts(l.Id, m.Start, m.End, null)) ModelState.AddModelError("", "Already booked for that time");
        if (!ModelState.IsValid) { ViewBag.Listing = l; return View(m); }
        Db.EquipBookings.Add(new EquipBooking { ListingId = l.Id, ProviderTenantId = l.TenantId, Title = l.Title, Start = m.Start, End = m.End, Address = m.Address, Amount = BookingMath.Amount(m.Start, m.End, l.RatePerHour, l.RatePerDay), RequesterName = Actor });
        await Db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Bookings));
    }

    async Task<bool> Conflicts(Guid listing, DateTime s, DateTime e, Guid? except) =>
        await Db.EquipBookings.IgnoreQueryFilters().AnyAsync(b => !b.IsDeleted && b.ListingId == listing && b.Status == BookingStatus.Confirmed && b.Id != except && b.Start < e && s < b.End);

    [HasPermission(Modules2.Equipment, "View")] public async Task<IActionResult> Bookings() => View(await Db.EquipBookings.AsNoTracking().OrderByDescending(b => b.Start).ToListAsync());

    [HttpPost, HasPermission(Modules2.Equipment, "Manage")]
    public async Task<IActionResult> Decide(Guid id, BookingStatus status)
    {
        var b = await Db.EquipBookings.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && x.ProviderTenantId == Me.TenantId); if (b == null) return NotFound();
        var ok = (b.Status, status) switch { (BookingStatus.Requested, BookingStatus.Confirmed) => true, (BookingStatus.Requested, BookingStatus.Rejected) => true, (BookingStatus.Confirmed, BookingStatus.Completed) => b.End <= DateTime.Now.AddDays(1), (BookingStatus.Confirmed, BookingStatus.Cancelled) => true, _ => false };
        if (!ok) return BadRequest();
        if (status == BookingStatus.Confirmed && await Conflicts(b.ListingId, b.Start, b.End, b.Id)) return BadRequest("Overlaps a confirmed booking");
        b.Status = status; await Db.SaveChangesAsync(); return RedirectToAction(nameof(My));
    }

    [HttpPost, HasPermission(Modules2.Equipment, "Edit")]
    public async Task<IActionResult> Cancel(Guid id) { var b = await Db.EquipBookings.FirstOrDefaultAsync(x => x.Id == id); if (b == null) return NotFound(); if (b.Status is not (BookingStatus.Requested or BookingStatus.Confirmed)) return BadRequest(); b.Status = BookingStatus.Cancelled; await Db.SaveChangesAsync(); return RedirectToAction(nameof(Bookings)); }
}

// ================= Experts =================
public class ExpertVm { [Required, StringLength(120)] public string Name { get; set; } = ""; [Required] public string? Qualification { get; set; } public string? Specialization { get; set; } public string? District { get; set; } [Range(0, 1e5)] public decimal FeeInr { get; set; } [StringLength(1000)] public string? Bio { get; set; } }
public class ConsultVm { public Guid ExpertProfileId { get; set; } [Required, StringLength(150)] public string Subject { get; set; } = ""; [Required, StringLength(2000)] public string Message { get; set; } = ""; public bool ShareFarmReport { get; set; } }

[Authorize]
public class ExpertsController(AppDbContext db, ICurrentUser me) : TenantController(db, me)
{
    [HasPermission(Modules2.Experts, "View")]
    public async Task<IActionResult> Index(string? q)
    {
        var query = Db.ExpertProfiles.IgnoreQueryFilters().AsNoTracking().Where(e => !e.IsDeleted && e.IsVerified);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(e => e.Name.Contains(q) || (e.Specialization != null && e.Specialization.Contains(q)) || (e.District != null && e.District.Contains(q)));
        ViewBag.Ratings = (await Db.Reviews.IgnoreQueryFilters().AsNoTracking().Where(r => r.TargetKind == "Expert").ToListAsync()).GroupBy(r => r.TargetTenantId).ToDictionary(g => g.Key, g => g.Average(r => r.Rating));
        return View(await query.ToListAsync());
    }

    [HasPermission(Modules2.Experts, "Manage")] public async Task<IActionResult> Profile() { var p = await Db.ExpertProfiles.AsNoTracking().FirstOrDefaultAsync(); ViewBag.Verified = p?.IsVerified ?? false; return View(p == null ? new ExpertVm() : new ExpertVm { Name = p.Name, Qualification = p.Qualification, Specialization = p.Specialization, District = p.District, FeeInr = p.FeeInr, Bio = p.Bio }); }
    [HttpPost, HasPermission(Modules2.Experts, "Manage")]
    public async Task<IActionResult> Profile(ExpertVm m)
    {
        if (!ModelState.IsValid) return View(m);
        var p = await Db.ExpertProfiles.FirstOrDefaultAsync(); if (p == null) { p = new ExpertProfile(); Db.ExpertProfiles.Add(p); }
        if (p.Qualification != m.Qualification) p.IsVerified = false; // qualification changes need re-verification
        p.Name = m.Name; p.Qualification = m.Qualification; p.Specialization = m.Specialization; p.District = m.District; p.FeeInr = m.FeeInr; p.Bio = m.Bio;
        await Db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Inbox));
    }

    [HasPermission(Modules2.Experts, "Add")]
    public async Task<IActionResult> Ask(Guid id) { var p = await Db.ExpertProfiles.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && x.IsVerified); if (p == null) return NotFound(); ViewBag.Expert = p; return View(new ConsultVm { ExpertProfileId = id }); }

    [HttpPost, HasPermission(Modules2.Experts, "Add")]
    public async Task<IActionResult> Ask(ConsultVm m)
    {
        var p = await Db.ExpertProfiles.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == m.ExpertProfileId && !x.IsDeleted && x.IsVerified); if (p == null) return NotFound();
        if (p.TenantId == Me.TenantId) return BadRequest();
        if (!ModelState.IsValid) { ViewBag.Expert = p; return View(m); }
        var c = new Consultation { ExpertProfileId = p.Id, ExpertTenantId = p.TenantId, Subject = m.Subject, ShareFarmReport = m.ShareFarmReport, Fee = p.FeeInr, FarmerName = Actor, ExpertName = p.Name };
        Db.Consultations.Add(c); Db.ConsultationMessages.Add(new ConsultationMessage { ConsultationId = c.Id, AuthorName = Actor, Body = m.Message });
        await Db.SaveChangesAsync(); return RedirectToAction(nameof(Thread), new { id = c.Id });
    }

    [HasPermission(Modules2.Experts, "View")] public async Task<IActionResult> Inbox() { ViewBag.Received = await Db.Consultations.IgnoreQueryFilters().AsNoTracking().Where(c => !c.IsDeleted && c.ExpertTenantId == Me.TenantId).OrderByDescending(c => c.CreatedAtUtc).ToListAsync(); return View(await Db.Consultations.AsNoTracking().OrderByDescending(c => c.CreatedAtUtc).ToListAsync()); }

    async Task<Consultation?> Participant(Guid id) => await Db.Consultations.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted && (c.TenantId == Me.TenantId || c.ExpertTenantId == Me.TenantId));

    [HasPermission(Modules2.Experts, "View")]
    public async Task<IActionResult> Thread(Guid id)
    {
        var c = await Participant(id); if (c == null) return NotFound();
        ViewBag.Messages = await Db.ConsultationMessages.IgnoreQueryFilters().AsNoTracking().Where(m => m.ConsultationId == id && !m.IsDeleted).OrderBy(m => m.CreatedAtUtc).ToListAsync();
        ViewBag.IsExpert = c.ExpertTenantId == Me.TenantId;
        if (c.ShareFarmReport && c.ExpertTenantId == Me.TenantId) // shared only with the farmer's explicit consent flag
        {
            var tx = await Db.FinanceTransactions.IgnoreQueryFilters().AsNoTracking().Where(t => !t.IsDeleted && t.TenantId == c.TenantId).ToListAsync();
            ViewBag.Report = new { Expense = tx.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount), Income = tx.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount), Crops = await Db.Crops.IgnoreQueryFilters().Where(x => !x.IsDeleted && x.TenantId == c.TenantId).Select(x => x.CropMaster!.NameEn + " — " + x.GrowthStage).ToListAsync() };
        }
        return View(c);
    }

    [HttpPost, HasPermission(Modules2.Experts, "Add")]
    public async Task<IActionResult> Reply(Guid id, string body)
    {
        var c = await Participant(id); if (c == null) return NotFound(); body = (body ?? "").Trim(); if (body.Length is 0 or > 2000 || c.Status == ConsultStatus.Closed) return BadRequest();
        var fromExpert = c.ExpertTenantId == Me.TenantId;
        Db.ConsultationMessages.Add(new ConsultationMessage { TenantId = Me.TenantId, ConsultationId = id, AuthorName = Actor, FromExpert = fromExpert, Body = body });
        if (fromExpert) c.Status = ConsultStatus.Answered; else if (c.Status == ConsultStatus.Answered) c.Status = ConsultStatus.Open;
        await Db.SaveChangesAsync(); return RedirectToAction(nameof(Thread), new { id });
    }

    [HttpPost, HasPermission(Modules2.Experts, "Edit")] public async Task<IActionResult> CloseThread(Guid id) { var c = await Participant(id); if (c == null) return NotFound(); c.Status = ConsultStatus.Closed; await Db.SaveChangesAsync(); return RedirectToAction(nameof(Inbox)); }
}

// ================= Reviews (only after a completed interaction) =================
[Authorize]
public class ReviewsController(AppDbContext db, ICurrentUser me) : TenantController(db, me)
{
    [HttpPost]
    public async Task<IActionResult> Create(string kind, Guid targetTenantId, int rating, string? comment, string? returnUrl)
    {
        if (rating is < 1 or > 5 || targetTenantId == Me.TenantId) return BadRequest();
        var t = Me.TenantId;
        var earned = kind switch
        {
            "Seller" => await Db.MarketOrders.IgnoreQueryFilters().AnyAsync(o => o.TenantId == t && o.SellerTenantId == targetTenantId && o.Status == OrderStatus.Delivered),
            "Shop" => await Db.ShopOrders.IgnoreQueryFilters().AnyAsync(o => o.TenantId == t && o.ShopTenantId == targetTenantId && o.Status == OrderStatus.Delivered),
            "Equipment" => await Db.EquipBookings.IgnoreQueryFilters().AnyAsync(b => b.TenantId == t && b.ProviderTenantId == targetTenantId && b.Status == BookingStatus.Completed),
            "Expert" => await Db.Consultations.IgnoreQueryFilters().AnyAsync(c => c.TenantId == t && c.ExpertTenantId == targetTenantId && c.Status != ConsultStatus.Open),
            _ => false
        };
        if (!earned) return BadRequest("You can review only after a completed order, booking or answered consultation");
        if (await Db.Reviews.AnyAsync(r => r.TargetTenantId == targetTenantId && r.TargetKind == kind)) return Conflict();
        Db.Reviews.Add(new Review { TargetTenantId = targetTenantId, TargetKind = kind, Rating = rating, Comment = comment?.Trim()[..Math.Min(500, comment.Trim().Length)], AuthorName = Actor });
        await Db.SaveChangesAsync(); return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }
}

// ================= Community =================
public class PostVm { [Required, StringLength(150)] public string Title { get; set; } = ""; [Required, StringLength(4000)] public string Body { get; set; } = ""; public string Group { get; set; } = "General"; }

[Authorize]
public class CommunityController(AppDbContext db, ICurrentUser me) : TenantController(db, me)
{
    const int AutoHideAt = 3;
    [HasPermission(Modules2.Community, "View")]
    public async Task<IActionResult> Index(string? group)
    {
        var blocked = await Db.UserBlocks.AsNoTracking().Select(b => b.BlockedTenantId).ToListAsync();
        var q = Db.CommunityPosts.IgnoreQueryFilters().AsNoTracking().Where(p => !p.IsDeleted && !p.IsHidden && !blocked.Contains(p.TenantId));
        if (!string.IsNullOrWhiteSpace(group)) q = q.Where(p => p.Group == group);
        ViewBag.Group = group; return View(await q.OrderByDescending(p => p.CreatedAtUtc).PageAsync(HttpContext));
    }

    [HasPermission(Modules2.Community, "Add")] public IActionResult Create() => View(new PostVm());
    [HttpPost, HasPermission(Modules2.Community, "Add")]
    public async Task<IActionResult> Create(PostVm m)
    {
        if (!ModelState.IsValid) return View(m);
        Db.CommunityPosts.Add(new CommunityPost { AuthorName = Actor, Group = string.IsNullOrWhiteSpace(m.Group) ? "General" : m.Group.Trim()[..Math.Min(40, m.Group.Trim().Length)], Title = m.Title, Body = m.Body, ByExpert = User.IsInRole(Roles.Expert) });
        await Db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }

    [HasPermission(Modules2.Community, "View")]
    public async Task<IActionResult> Post(Guid id)
    {
        var p = await Db.CommunityPosts.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && (!x.IsHidden || x.TenantId == Me.TenantId || Me.IsSuperAdmin)); if (p == null) return NotFound();
        ViewBag.Comments = await Db.CommunityComments.IgnoreQueryFilters().AsNoTracking().Where(c => c.PostId == id && !c.IsDeleted).OrderBy(c => c.CreatedAtUtc).ToListAsync(); return View(p);
    }

    [HttpPost, HasPermission(Modules2.Community, "Add")]
    public async Task<IActionResult> Comment(Guid id, string body, [FromServices] KrushiMitra.Web.Services.VisitNotifier notify)
    {
        body = (body ?? "").Trim(); if (body.Length is 0 or > 1500) return BadRequest();
        var post = await Db.CommunityPosts.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && !x.IsHidden); if (post == null) return NotFound();
        Db.CommunityComments.Add(new CommunityComment { PostId = id, AuthorName = Actor, Body = body, ByExpert = User.IsInRole(Roles.Expert) }); await Db.SaveChangesAsync();
        if (post.TenantId != Me.TenantId) await notify.NotifyAsync(post.TenantId, $"act:reply:{Guid.NewGuid():N}", "Push.Reply", $"{Actor}: {post.Title}");
        return RedirectToAction(nameof(Post), new { id });
    }

    [HttpPost, HasPermission(Modules2.Community, "View")]
    public async Task<IActionResult> Report(Guid id, string reason)
    {
        var p = await Db.CommunityPosts.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted); if (p == null) return NotFound();
        if (await Db.ContentReports.AnyAsync(r => r.PostId == id)) return RedirectToAction(nameof(Index)); // one report per reporting tenant
        Db.ContentReports.Add(new ContentReport { PostId = id, Reason = (reason ?? "").Trim()[..Math.Min(300, (reason ?? "").Trim().Length)] });
        p.ReportCount++; if (p.ReportCount >= AutoHideAt) p.IsHidden = true; // hidden pending moderator review
        await Db.SaveChangesAsync(); TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }

    [HttpPost, HasPermission(Modules2.Community, "View")]
    public async Task<IActionResult> Block(Guid tenantId)
    {
        if (tenantId == Me.TenantId || await Db.UserBlocks.AnyAsync(b => b.BlockedTenantId == tenantId)) return RedirectToAction(nameof(Index));
        Db.UserBlocks.Add(new UserBlock { BlockedTenantId = tenantId }); await Db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }

    [HttpPost, HasPermission(Modules2.Community, "Delete")]
    public async Task<IActionResult> Delete(Guid id) { var p = await Db.CommunityPosts.FirstOrDefaultAsync(x => x.Id == id); if (p == null) return NotFound(); Db.CommunityPosts.Remove(p); await Db.SaveChangesAsync(); return RedirectToAction(nameof(Index)); }
}
