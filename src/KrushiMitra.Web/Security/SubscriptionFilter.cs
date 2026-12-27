using KrushiMitra.Application.Abstractions;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace KrushiMitra.Web.Security;

/// <summary>With App:RequireSubscription on, every signed-in page needs a paid plan or a running trial.
/// What stays open is what a person needs to pay, get help, or take their data away.</summary>
public class SubscriptionFilter(ICurrentUser me, PlanService plans) : IAsyncActionFilter
{
    static readonly HashSet<string> Open = new() { "Account", "Subscription", "Help", "Privacy", "Profile", "Admin", "AdminTools" };

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var action = context.ActionDescriptor as ControllerActionDescriptor;
        var open = action == null || Open.Contains(action.ControllerName) || context.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any();
        if (!open && me.UserId != null && !me.IsSuperAdmin && !await plans.HasAccessAsync(me.TenantId))
        {
            context.Result = new LocalRedirectResult("/Subscription");
            return;
        }
        await next();
    }
}
