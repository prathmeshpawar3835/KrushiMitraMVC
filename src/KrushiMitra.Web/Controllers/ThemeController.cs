using KrushiMitra.Application.Abstractions;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KrushiMitra.Web.Controllers;

[Authorize]
public class ThemeController(ThemeStore themes, ICurrentUser me) : Controller
{
    public async Task<IActionResult> Index() => View(await themes.GetAsync(me.UserId) ?? ThemeSettings.Default);

    [HttpPost]
    public async Task<IActionResult> Save(ThemeSettings theme, bool motionOff)
    {
        theme = theme with { Motion = !motionOff };
        if (!theme.IsValid) { TempData["Err"] = "Val.Invalid"; return RedirectToAction(nameof(Index)); }
        await themes.SaveAsync(me.UserId!.Value, theme);
        TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Reset()
    {
        await themes.SaveAsync(me.UserId!.Value, null);
        TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index));
    }
}
