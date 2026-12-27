using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

/// <summary>Changing one's own password.</summary>
[Authorize]
public class PasswordController(UserManager<AppUser> users, SignInManager<AppUser> signIn) : Controller
{
    [HttpGet] public IActionResult Index() => View();

    [HttpPost]
    public async Task<IActionResult> Index(string current, string password, string again)
    {
        var user = await users.GetUserAsync(User); if (user == null) return Challenge();
        if (password != again) { TempData["Err"] = "Pw.Mismatch"; return View(); }
        var result = await users.ChangePasswordAsync(user, current ?? "", password ?? "");
        if (!result.Succeeded) { TempData["Err"] = result.Errors.Any(e => e.Code == "PasswordMismatch") ? "Pw.Wrong" : "Pw.Weak"; return View(); }
        await signIn.RefreshSignInAsync(user); // other devices are signed out, this one stays
        TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }
}

/// <summary>The platform admin creates accounts and gives a new password to someone who has forgotten theirs.</summary>
[Authorize, HasPermission(Modules.Admin, "Manage")]
public class AdminAccountsController(AppDbContext db, UserManager<AppUser> users) : Controller
{
    async Task<bool> StrongAsync(AppUser user, string? password)
    {
        foreach (var v in users.PasswordValidators) if (!(await v.ValidateAsync(users, user, password)).Succeeded) return false;
        return true;
    }

    [HttpPost]
    public async Task<IActionResult> Reset(Guid id, string password)
    {
        var u = await users.FindByIdAsync(id.ToString()); if (u == null) return NotFound();
        if (await users.IsInRoleAsync(u, Roles.SuperAdmin)) return BadRequest(); // an admin changes their own
        if (!await StrongAsync(u, password)) TempData["Err"] = "Pw.Weak";
        else
        {
            u.PasswordHash = users.PasswordHasher.HashPassword(u, password);
            await users.UpdateSecurityStampAsync(u); // saves, and ends their sessions
            await users.SetLockoutEndDateAsync(u, u.LockoutEnd > DateTimeOffset.UtcNow.AddYears(1) ? u.LockoutEnd : null);
            TempData["ok"] = "Common.Saved";
        }
        return RedirectToAction("Users", "Admin");
    }

    [HttpPost]
    public async Task<IActionResult> Create(string fullName, string phone, TenantKind kind, string password)
    {
        IActionResult Back(string key) { TempData["Err"] = key; return RedirectToAction("Users", "Admin"); }
        var mobile = VetLedger.Last10(string.Concat((phone ?? "").Where(char.IsDigit).Select(c => (int)char.GetNumericValue(c))));
        if (string.IsNullOrWhiteSpace(fullName) || mobile == "" || !AccountTypes.All.TryGetValue(kind, out var type)) return Back("Val.Invalid");
        if ((await db.Users.Where(u => u.PhoneNumber != null && u.PhoneNumber.EndsWith(mobile)).AnyAsync())) return Back("Auth.PhoneUsed");
        var user = new AppUser { FullName = fullName.Trim(), PhoneNumber = mobile, Language = "mr" };
        user.UserName = user.Email = $"{Guid.NewGuid():N}{AppUserEmail.NoEmail}";
        if (!await StrongAsync(user, password)) return Back("Pw.Weak");
        var tenant = new Tenant { Name = user.FullName, Kind = kind };
        db.Tenants.Add(tenant); await db.SaveChangesAsync();
        user.TenantId = tenant.Id;
        if (!(await users.CreateAsync(user, password)).Succeeded) { db.Tenants.Remove(tenant); await db.SaveChangesAsync(); return Back("Val.Invalid"); }
        await users.AddToRoleAsync(user, type.Role);
        if (await db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Code == "FREE") is { } free) { db.TenantSubscriptions.Add(new TenantSubscription { TenantId = tenant.Id, PlanId = free.Id, EndUtc = DateTime.UtcNow.AddYears(100) }); await db.SaveChangesAsync(); }
        TempData["ok"] = "Common.Saved"; return RedirectToAction("Users", "Admin");
    }

    /// <summary>A copy of the database is written on the server itself; it is never sent to a browser.</summary>
    [HttpPost]
    public async Task<IActionResult> Backup([FromServices] IWebHostEnvironment env)
    {
        var name = $"KrushiMitra-{DateTime.Now:yyyyMMdd-HHmmss}";
        try
        {
            if (db.Database.IsSqlServer())
            {
                // a bare file name goes to the database server's own backup folder
                var database = db.Database.GetDbConnection().Database; var file = name + ".bak";
                await db.Database.ExecuteSqlInterpolatedAsync($"BACKUP DATABASE {database} TO DISK = {file}");
                TempData["backup"] = file;
            }
            else if (db.Database.IsSqlite())
            {
                var file = Path.Combine(Directory.CreateDirectory(Path.Combine(env.ContentRootPath, "App_Data", "backups")).FullName, name + ".db");
                await db.Database.ExecuteSqlInterpolatedAsync($"VACUUM INTO {file}");
                TempData["backup"] = file;
            }
            else TempData["Err"] = "Bk.Unsupported";
        }
        catch (System.Data.Common.DbException e)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<AdminAccountsController>>().LogError(e, "Database backup failed");
            TempData["Err"] = "Bk.Failed";
        }
        return RedirectToAction("Users", "Admin");
    }
}
