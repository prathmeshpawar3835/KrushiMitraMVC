using System.Text;
using System.Text.Json.Nodes;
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

[Authorize]
public class SubscriptionController(AppDbContext db, ICurrentUser me, PlanService plans, RazorpayClient rz, IWebHostEnvironment env, IConfiguration cfg, ILogger<SubscriptionController> log) : Controller
{
    public async Task<IActionResult> Index()
    {
        var all = await db.SubscriptionPlans.Where(p => p.IsActive).ToListAsync();
        var tenant = await db.Tenants.IgnoreQueryFilters().FirstAsync(t => t.Id == me.TenantId);
        ViewBag.Plans = all.Where(p => p.Audience == tenant.Kind && (!plans.Required || p.PriceInr > 0)).OrderBy(p => p.PriceInr).ToList();
        ViewBag.Required = plans.Required; ViewBag.Locked = !me.IsSuperAdmin && !await plans.HasAccessAsync(me.TenantId);
        ViewBag.TrialEnds = plans.Required && !await plans.HasPaidAsync(me.TenantId) ? await plans.TrialEndsAsync(me.TenantId) : (DateTime?)null;
        ViewBag.Current = await plans.GetPlanAsync(me.TenantId);
        ViewBag.Sub = (await db.TenantSubscriptions.Where(s => s.TenantId == me.TenantId).ToListAsync()).OrderByDescending(s => s.EndUtc).FirstOrDefault();
        ViewBag.Configured = rz.Options.IsConfigured; ViewBag.Test = rz.Options.IsTest; ViewBag.DevActivation = DevActivationAllowed;
        ViewBag.Payments = (await db.PaymentRecords.Where(p => p.TenantId == me.TenantId).ToListAsync()).OrderByDescending(p => p.CreatedAtUtc).Take(10).ToList();
        ViewBag.Used = await UsageAsync(); return View();
    }

    bool DevActivationAllowed => env.IsDevelopment() && cfg.GetValue("Payments:AllowDevActivation", false);

    async Task<(int Farms, int Plots, int Users)> UsageAsync() => (await db.Farms.CountAsync(), await db.Plots.CountAsync(), await db.Users.IgnoreQueryFilters().CountAsync(u => u.TenantId == me.TenantId));

    async Task<(SubscriptionPlan? Plan, Coupon? Coupon, decimal Price, string? Error)> PriceAsync(Guid planId, string? code)
    {
        var kind = await db.Tenants.IgnoreQueryFilters().Where(t => t.Id == me.TenantId).Select(t => t.Kind).FirstAsync();
        var plan = await db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == planId && p.IsActive && p.Audience == kind); if (plan == null) return (null, null, 0, "Plan not found");
        Coupon? c = null;
        if (!string.IsNullOrWhiteSpace(code))
        {
            var norm = code.Trim().ToUpperInvariant(); c = await db.Coupons.FirstOrDefaultAsync(x => x.Code == norm);
            if (c == null || !c.IsActive || c.ValidTill < DateTime.UtcNow || c.Used >= c.MaxUses) return (plan, null, plan.PriceInr, "Invalid or expired coupon");
        }
        return (plan, c, CouponMath.Apply(plan.PriceInr, c?.Percent ?? 0), null);
    }

    [HttpPost, HasPermission(Modules.Subscriptions, "Manage")]
    public async Task<IActionResult> Checkout(Guid planId, string? coupon)
    {
        var (plan, c, price, err) = await PriceAsync(planId, coupon);
        if (plan == null || err != null) { TempData["Err"] = err; return RedirectToAction(nameof(Index)); }
        var rec = new PaymentRecord { TenantId = me.TenantId, PlanId = plan.Id, Amount = price, CouponCode = c?.Code, Mode = rz.Options.IsTest ? "test" : "live" };
        if (price == 0) { rec.Status = PaymentStatus.Paid; db.PaymentRecords.Add(rec); await ActivateAsync(plan, c); await db.SaveChangesAsync(); return RedirectToAction(nameof(Index)); }
        if (!rz.Options.IsConfigured) { TempData["Err"] = "Online payment is not configured on this server."; return RedirectToAction(nameof(Index)); }
        var order = await rz.CreateOrderAsync(price, rec.Id.ToString("N")[..20]);
        if (order == null) { TempData["Err"] = "Could not start the payment. Please try again."; return RedirectToAction(nameof(Index)); }
        rec.RazorpayOrderId = order; db.PaymentRecords.Add(rec); await db.SaveChangesAsync();
        ViewBag.Order = order; ViewBag.Amount = price; ViewBag.Plan = plan; ViewBag.Key = rz.Options.KeyId; ViewBag.Test = rz.Options.IsTest; return View("Pay");
    }

    /// <summary>Client callback. Access is granted only after the HMAC signature verifies; the webhook is a second, independent path.</summary>
    [HttpPost]
    public async Task<IActionResult> Verify(string razorpay_order_id, string razorpay_payment_id, string razorpay_signature)
    {
        var rec = await db.PaymentRecords.FirstOrDefaultAsync(p => p.RazorpayOrderId == razorpay_order_id && p.TenantId == me.TenantId);
        if (rec == null) return NotFound();
        if (!RazorpaySigner.VerifyPayment(razorpay_order_id, razorpay_payment_id, razorpay_signature, rz.Options.KeySecret ?? "")) { rec.Status = PaymentStatus.Failed; await db.SaveChangesAsync(); log.LogWarning("Bad payment signature for order {Order}", razorpay_order_id); TempData["Err"] = "Payment could not be verified."; return RedirectToAction(nameof(Index)); }
        await SettleAsync(rec, razorpay_payment_id); TempData["Ok"] = "Payment verified. Plan activated."; return RedirectToAction(nameof(Index));
    }

    [AllowAnonymous, HttpPost("/api/razorpay/webhook"), IgnoreAntiforgeryToken]
    public async Task<IActionResult> Webhook()
    {
        using var sr = new StreamReader(Request.Body, Encoding.UTF8); var body = await sr.ReadToEndAsync();
        if (!RazorpaySigner.VerifyWebhook(body, Request.Headers["X-Razorpay-Signature"].ToString(), rz.Options.WebhookSecret ?? "")) return Unauthorized();
        var json = JsonNode.Parse(body); var ev = json?["event"]?.GetValue<string>();
        var pay = json?["payload"]?["payment"]?["entity"]; var orderId = pay?["order_id"]?.GetValue<string>(); var payId = pay?["id"]?.GetValue<string>();
        if (ev == "payment.captured" && orderId != null && payId != null)
        {
            var rec = await db.PaymentRecords.FirstOrDefaultAsync(p => p.RazorpayOrderId == orderId);
            if (rec != null) { await SettleAsync(rec, payId, fromWebhook: true); }
        }
        return Ok(); // unknown events are acknowledged so Razorpay does not retry forever
    }

    /// <summary>Idempotent: a payment id settles at most once even if callback and webhook both arrive.</summary>
    async Task SettleAsync(PaymentRecord rec, string paymentId, bool fromWebhook = false)
    {
        if (rec.Status == PaymentStatus.Paid) return;
        if (await db.PaymentRecords.AnyAsync(p => p.RazorpayPaymentId == paymentId)) return;
        rec.RazorpayPaymentId = paymentId; rec.Status = PaymentStatus.Paid;
        var plan = await db.SubscriptionPlans.FirstAsync(p => p.Id == rec.PlanId);
        Coupon? c = rec.CouponCode == null ? null : await db.Coupons.FirstOrDefaultAsync(x => x.Code == rec.CouponCode);
        await ActivateAsync(plan, c, rec.TenantId);
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { log.LogInformation("Duplicate settlement ignored for {Pay}", paymentId); }
    }

    async Task ActivateAsync(SubscriptionPlan plan, Coupon? coupon, Guid? tenantId = null)
    {
        var tid = tenantId ?? me.TenantId; var now = DateTime.UtcNow;
        var current = (await db.TenantSubscriptions.Where(s => s.TenantId == tid && s.PlanId == plan.Id).ToListAsync()).OrderByDescending(s => s.EndUtc).FirstOrDefault();
        var start = current != null && current.EndUtc > now ? current.EndUtc : now; // renewal extends rather than overlaps
        db.TenantSubscriptions.Add(new TenantSubscription { TenantId = tid, PlanId = plan.Id, Status = SubscriptionStatus.Active, StartUtc = now, EndUtc = start.AddDays(plan.BillingDays) });
        if (coupon != null) coupon.Used++;
    }

    /// <summary>Local development convenience only; disabled unless Development AND Payments:AllowDevActivation. Recorded as mode "dev", never "live".</summary>
    [HttpPost, HasPermission(Modules.Subscriptions, "Manage")]
    public async Task<IActionResult> DevActivate(Guid planId)
    {
        if (!DevActivationAllowed) return NotFound();
        var plan = await db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == planId); if (plan == null) return NotFound();
        db.PaymentRecords.Add(new PaymentRecord { TenantId = me.TenantId, PlanId = plan.Id, Amount = 0, Status = PaymentStatus.Paid, Mode = "dev" });
        await ActivateAsync(plan, null); await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }
}
