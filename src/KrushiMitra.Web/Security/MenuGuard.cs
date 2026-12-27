using KrushiMitra.Application.Abstractions;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace KrushiMitra.Web.Security;

/// <summary>A menu the admin switched off for someone is also closed to them when the address is typed in.</summary>
public class MenuGuard(ICurrentUser me, MenuStore menus) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (!me.IsAuthenticated || me.IsSuperAdmin || NavMenu.Owner(context.HttpContext.Request.Path.Value ?? "") is not { } menu) return;
        if ((await menus.HiddenAsync(me.UserId)).Contains(menu)) context.Result = new ForbidResult();
    }
}
