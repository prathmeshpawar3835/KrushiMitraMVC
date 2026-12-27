using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public record ProfilePage(AppUser User, List<string> Roles, Tenant Tenant, SubscriptionPlan? Plan, VetProfile? Vet);

/// <summary>Who is signed in: only ever the caller's own details.</summary>
[Authorize]
public class ProfileController(AppDbContext db, ICurrentUser me, UserManager<AppUser> users, PlanService plans) : Controller
{
    public async Task<IActionResult> Index()
    {
        var user = await users.GetUserAsync(User); if (user == null) return Challenge();
        var tenant = await db.Tenants.IgnoreQueryFilters().AsNoTracking().FirstAsync(t => t.Id == user.TenantId);
        var vet = tenant.Kind == Domain.Common.TenantKind.Vet ? await db.VetProfiles.AsNoTracking().FirstOrDefaultAsync() : null;
        return View(new ProfilePage(user, (await users.GetRolesAsync(user)).ToList(), tenant, me.IsSuperAdmin ? null : await plans.GetPlanAsync(tenant.Id), vet));
    }
}
