using System.ComponentModel.DataAnnotations;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

/// <summary>"Email" holds whatever the person signs in with: an email address or their mobile number.</summary>
public class LoginVm { [Required] public string Email { get; set; } = ""; [Required, DataType(DataType.Password)] public string Password { get; set; } = ""; public bool RememberMe { get; set; } public string? ReturnUrl { get; set; } }
public class RegisterVm
{
    [Required] public string FullName { get; set; } = ""; [EmailAddress] public string? Email { get; set; }
    [Required, Phone] public string Phone { get; set; } = ""; [Required, DataType(DataType.Password), MinLength(8)] public string Password { get; set; } = "";
    public string? Village { get; set; } public string? Taluka { get; set; } public string? District { get; set; }
    [Range(typeof(bool), "true", "true", ErrorMessage = "Val.Consent")] public bool Consent { get; set; }
    [Required] public TenantKind AccountType { get; set; } = TenantKind.Farmer;
    public string? BusinessName { get; set; }
}

public static class AppUserEmail
{
    public const string NoEmail = "@mobile.invalid";
}

public static class AccountTypes
{
    /// <summary>The only account types a visitor may pick, each with its fixed role and landing page. Admin and staff roles are never self-service.</summary>
    public static readonly IReadOnlyDictionary<TenantKind, (string Role, string Home, string LabelKey)> All = new Dictionary<TenantKind, (string, string, string)>
    {
        [TenantKind.Farmer] = (Roles.Farmer, "/Farms/Create", "Acc.Farmer"),
        [TenantKind.Vet] = (Roles.Veterinarian, "/Vets/Profile", "Acc.Vet"),
        [TenantKind.Dairy] = (Roles.DairyOwner, "/Dairy/Settings", "Acc.Dairy"),
        [TenantKind.Shop] = (Roles.ShopOwner, "/Shops/Profile", "Acc.Shop"),
        [TenantKind.Trader] = (Roles.Trader, "/Marketplace", "Acc.Trader"),
        [TenantKind.Expert] = (Roles.Expert, "/Experts/Profile", "Acc.Expert"),
        [TenantKind.EquipmentProvider] = (Roles.EquipmentProvider, "/Equipment/My", "Acc.Equipment"),
    };
}

[AllowAnonymous, EnableRateLimiting("auth")]
public class AccountController(SignInManager<AppUser> signIn, UserManager<AppUser> users, AppDbContext db, ILogger<AccountController> log, IConfiguration cfg, KrushiMitra.Web.Services.VisitNotifier notifier) : Controller
{
    [HttpGet] public IActionResult Login(string? returnUrl) => View(new LoginVm { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Login(LoginVm m)
    {
        if (!ModelState.IsValid) return View(m);
        var user = m.Email.Contains('@') ? await users.FindByEmailAsync(m.Email.Trim()) : await ByMobileAsync(m.Email);
        var res = user == null ? Microsoft.AspNetCore.Identity.SignInResult.Failed : await signIn.PasswordSignInAsync(user, m.Password, m.RememberMe, lockoutOnFailure: true);
        if (user != null)
        {
            db.LoginHistories.Add(new LoginHistory { UserId = user.Id, TenantId = user.TenantId, Success = res.Succeeded, IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(), UserAgent = Request.Headers.UserAgent.ToString()[..Math.Min(200, Request.Headers.UserAgent.ToString().Length)] });
            await db.SaveChangesAsync();
        }
        if (res.Succeeded)
        {
            SetCulture(user!.Language);
            return LocalRedirect(Url.IsLocalUrl(m.ReturnUrl) ? m.ReturnUrl! : "/");
        }
        ModelState.AddModelError("", res.IsLockedOut ? "Auth.LockedOut" : "Auth.InvalidLogin"); // same message for unknown user / bad password
        return View(m);
    }

    /// <summary>The last ten digits, also when typed with Marathi or Hindi numerals, spaces or +91. "" when too short.</summary>
    static string Mobile(string? text)
    {
        var digits = string.Concat((text ?? "").Where(char.IsDigit).Select(c => (int)char.GetNumericValue(c)));
        return digits.Length >= 10 ? digits[^10..] : "";
    }

    async Task<List<Guid>> AccountsWithMobileAsync(string mobile)
    {
        if (mobile == "") return new();
        var like = KrushiMitra.Web.Services.VetLedger.PhoneLike(mobile);
        return (await users.Users.AsNoTracking().Where(u => !u.IsDeleted && u.PhoneNumber != null && EF.Functions.Like(u.PhoneNumber, like)).Select(u => new { u.Id, u.PhoneNumber }).ToListAsync())
            .Where(u => Mobile(u.PhoneNumber) == mobile).Select(u => u.Id).ToList();
    }

    /// <summary>A number that two accounts share identifies neither of them; those people sign in with their email.</summary>
    async Task<AppUser?> ByMobileAsync(string text)
    {
        var ids = await AccountsWithMobileAsync(Mobile(text));
        return ids.Count == 1 ? await users.FindByIdAsync(ids[0].ToString()) : null;
    }

    [HttpGet] public IActionResult Register(TenantKind? type) => View(new RegisterVm { AccountType = type is { } t && AccountTypes.All.ContainsKey(t) ? t : TenantKind.Farmer });

    [HttpPost]
    public async Task<IActionResult> Register(RegisterVm m)
    {
        if (!ModelState.IsValid) return View(m);
        if (cfg.GetValue("App:FarmerOnly", false) && m.AccountType is not (TenantKind.Vet or TenantKind.Dairy)) m.AccountType = TenantKind.Farmer; // farmer, vet and dairy mode
        if (!AccountTypes.All.TryGetValue(m.AccountType, out var type)) { ModelState.AddModelError(nameof(m.AccountType), "Val.Invalid"); return View(m); }
        // the mobile number is also a way to sign in, so it may belong to one account only
        if ((await AccountsWithMobileAsync(Mobile(m.Phone))).Count > 0) { ModelState.AddModelError(nameof(m.Phone), "Auth.PhoneUsed"); return View(m); }
        if (string.IsNullOrWhiteSpace(m.Email) && Mobile(m.Phone) == "") { ModelState.AddModelError(nameof(m.Phone), "Auth.PhoneShort"); return View(m); }
        // Identity wants an address for every account; without one a random placeholder that can never receive mail stands in
        var email = string.IsNullOrWhiteSpace(m.Email) ? $"{Guid.NewGuid():N}{AppUserEmail.NoEmail}" : m.Email.Trim();
        var business = m.BusinessName?.Trim();
        var tenant = new Tenant { Name = m.AccountType != TenantKind.Farmer && !string.IsNullOrEmpty(business) ? business[..Math.Min(business.Length, 120)] : m.FullName, Kind = m.AccountType };
        db.Tenants.Add(tenant); await db.SaveChangesAsync();
        var lang = Request.Cookies[CookieRequestCultureProvider.DefaultCookieName]?.Contains("uic=en") == true ? "en" : Request.Cookies[CookieRequestCultureProvider.DefaultCookieName]?.Contains("uic=hi") == true ? "hi" : "mr";
        var user = new AppUser { UserName = email, Email = email, PhoneNumber = string.Concat(m.Phone.Trim().Select(ch => char.IsDigit(ch) ? ((int)char.GetNumericValue(ch)).ToString() : ch.ToString())), FullName = m.FullName, TenantId = tenant.Id, Village = m.Village, Taluka = m.Taluka, District = m.District, Language = lang, PrivacyConsent = true, ConsentAtUtc = DateTime.UtcNow };
        var res = await users.CreateAsync(user, m.Password);
        if (!res.Succeeded) { foreach (var e in res.Errors) ModelState.AddModelError("", e.Description); db.Tenants.Remove(tenant); await db.SaveChangesAsync(); return View(m); }
        await users.AddToRoleAsync(user, type.Role); // role comes from the whitelist above, never from the request
        var free = db.SubscriptionPlans.FirstOrDefault(p => p.Code == "FREE");
        if (free != null) { db.TenantSubscriptions.Add(new TenantSubscription { TenantId = tenant.Id, PlanId = free.Id, EndUtc = DateTime.UtcNow.AddYears(100) }); await db.SaveChangesAsync(); }
        log.LogInformation("Registered tenant {Tenant}", tenant.Id);
        await TellAdminsAsync(user, m.AccountType);
        await signIn.SignInAsync(user, false);
        return Redirect(type.Home);
    }

    /// <summary>Every new registration reaches the administrator at once, in the app and on their phone.</summary>
    async Task TellAdminsAsync(AppUser user, TenantKind kind)
    {
        try
        {
            var who = string.Join(", ", new[] { user.FullName, kind.ToString(), user.PhoneNumber, user.Village, user.Taluka, user.District }.Where(x => !string.IsNullOrWhiteSpace(x)));
            foreach (var tenant in (await users.GetUsersInRoleAsync(KrushiMitra.Domain.Common.Roles.SuperAdmin)).Select(a => a.TenantId).Distinct())
                await notifier.NotifyAsync(tenant, $"signup:{user.Id}", "Push.Signup", who);
        }
        catch (Exception e) { log.LogWarning(e, "The administrator could not be told about a new registration"); } // the registration itself has succeeded
    }

    [HttpPost] public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return Redirect("/Account/Login"); }
    public IActionResult Denied() => View();

    void SetCulture(string code)
    {
        var full = code == "mr" ? "mr-IN" : code == "hi" ? "hi-IN" : "en-IN";
        Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName, CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(full)), new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), HttpOnly = true, IsEssential = true });
    }
}
