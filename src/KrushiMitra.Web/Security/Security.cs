using System.Security.Claims;
using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace KrushiMitra.Web.Security;

public static class Claims
{
    public const string Tenant = "tenant_id"; public const string Perms = "perms";

    /// <summary>All permissions in one short claim, ";Farms:Add,View;Crops:View;". One claim each made the sign-in cookie
    /// larger than some web servers accept.</summary>
    public static string Pack(IEnumerable<(string Module, string Action)> perms) =>
        ";" + string.Concat(perms.GroupBy(p => p.Module).OrderBy(g => g.Key).Select(g => $"{g.Key}:{string.Join(",", g.Select(p => p.Action).Distinct().OrderBy(a => a))};"));

    public static bool Allows(string? packed, string module, string action)
    {
        if (packed == null) return false;
        var start = packed.IndexOf($";{module}:", StringComparison.Ordinal);
        if (start < 0) return false;
        start += module.Length + 2;
        return packed[start..packed.IndexOf(';', start)].Split(',').Contains(action);
    }
}

public class CurrentUser(IHttpContextAccessor accessor, IConfiguration cfg) : ICurrentUser
{
    ClaimsPrincipal? P => accessor.HttpContext?.User;
    public bool IsAuthenticated => P?.Identity?.IsAuthenticated == true;
    public Guid? UserId => Guid.TryParse(P?.FindFirstValue(ClaimTypes.NameIdentifier), out var g) ? g : null;
    public Guid TenantId => Guid.TryParse(P?.FindFirstValue(Claims.Tenant), out var g) ? g : Guid.Empty;
    public bool IsSuperAdmin => P?.IsInRole(Roles.SuperAdmin) == true;
    // The platform admin manages the platform; farm screens (and therefore farmers' records) are not opened to that account.
    static readonly string[] AdminModules = { Modules.Dashboard, Modules.Admin, Modules.Roles, Modules2.Schemes, Modules2.Support, Modules2.Assistant, Modules2.Notifications };
    // App:FarmerOnly hides the screens that need shop / trader / expert / equipment accounts.
    static readonly string[] ProviderModules = { Modules2.Marketplace, Modules2.Shops, Modules2.Equipment, Modules2.Experts };

    public bool HasPermission(string module, string action)
    {
        if (cfg.GetValue("App:FarmerOnly", false) && ProviderModules.Contains(module)) return false;
        return IsSuperAdmin ? AdminModules.Contains(module) : Claims.Allows(P?.FindFirstValue(Claims.Perms), module, action);
    }
}

/// <summary>Adds tenant and role-derived permission claims at sign-in. Permissions come from the DB (RolePermissions), so custom roles work.</summary>
public class AppClaimsFactory(UserManager<AppUser> um, RoleManager<AppRole> rm, IOptions<IdentityOptions> o, IServiceProvider sp)
    : UserClaimsPrincipalFactory<AppUser, AppRole>(um, rm, o)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var id = await base.GenerateClaimsAsync(user);
        id.AddClaim(new Claim(Claims.Tenant, user.TenantId.ToString()));
        id.AddClaim(new Claim("lang", user.Language));
        id.AddClaim(new Claim("name_full", user.FullName));
        var roleNames = await UserManager.GetRolesAsync(user);
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var roleIds = await db.Roles.Where(r => roleNames.Contains(r.Name!)).Select(r => r.Id).ToListAsync();
        var perms = await db.RolePermissions.IgnoreQueryFilters().Where(p => roleIds.Contains(p.RoleId) && !p.IsDeleted).Select(p => new { p.Module, p.Action }).Distinct().ToListAsync();
        id.AddClaim(new Claim(Claims.Perms, Claims.Pack(perms.Select(p => (p.Module, p.Action)))));
        return id;
    }
}

/// <summary>Server-side enforcement: [HasPermission("Spray","Add")]. Hiding menus is cosmetic; this is the real gate.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class HasPermissionAttribute(string module, string action) : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext ctx)
    {
        var user = ctx.HttpContext.RequestServices.GetRequiredService<ICurrentUser>();
        if (!user.IsAuthenticated) { ctx.Result = new ChallengeResult(); return; }
        if (!user.HasPermission(module, action)) ctx.Result = new ForbidResult();
    }
}
