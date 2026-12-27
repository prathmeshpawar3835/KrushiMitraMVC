using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Crud;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KrushiMitra.Web.Controllers;

public class CrudVm { public ICrudModule Spec { get; set; } = null!; public List<Dictionary<string, string>> Rows { get; set; } = new(); public Dictionary<string, string> Values { get; set; } = new(); public Dictionary<string, string> Errors { get; set; } = new(); public Dictionary<string, List<(string, string)>> Options { get; set; } = new(); public Guid? Id { get; set; } public string? Q { get; set; } public bool CanAdd, CanEdit, CanDelete; }

/// <summary>One audited code path for all simple record-keeping modules: permission, tenant scope, plan feature gate, validation, FK ownership.</summary>
[Authorize, Route("m/{slug}")]
public class ModulesController(AppDbContext db, ICurrentUser me, PlanService plans) : Controller
{
    async Task<(ICrudModule? spec, IActionResult? fail)> Resolve(string slug, string action)
    {
        var spec = CrudRegistry.Find(slug); if (spec == null) return (null, NotFound());
        var needAdmin = spec.Global && action != "View";
        if (!(needAdmin ? me.HasPermission(Modules.Admin, "Manage") : me.HasPermission(spec.Module, action))) return (null, Forbid());
        if (spec.Feature != null && !me.IsSuperAdmin && !await plans.HasFeatureAsync(me.TenantId, spec.Feature)) { TempData["warn"] = "Plan.Upgrade"; return (null, RedirectToAction("Index", "Subscription")); }
        return (spec, null);
    }
    async Task<CrudVm> Vm(ICrudModule spec)
    {
        var vm = new CrudVm { Spec = spec, CanAdd = !spec.Global ? me.HasPermission(spec.Module, "Add") : me.HasPermission(Modules.Admin, "Manage"), CanEdit = !spec.Global ? me.HasPermission(spec.Module, "Edit") : me.HasPermission(Modules.Admin, "Manage"), CanDelete = !spec.Global ? me.HasPermission(spec.Module, "Delete") : me.HasPermission(Modules.Admin, "Manage") };
        foreach (var f in spec.Fields.Where(f => f.Kind == FK.Select)) vm.Options[f.Options!] = await spec.OptionsAsync(db, f.Options!);
        return vm;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string slug, string? q)
    {
        var (spec, fail) = await Resolve(slug, "View"); if (fail != null) return fail;
        var vm = await Vm(spec!); vm.Q = q; vm.Rows = await spec!.ListAsync(db, q); return View("~/Views/Crud/Index.cshtml", vm);
    }

    [HttpGet("create")]
    public async Task<IActionResult> Create(string slug) { var (spec, fail) = await Resolve(slug, "Add"); if (fail != null) return fail; var vm = await Vm(spec!); vm.Values = new() { ["Date"] = DateTime.Today.ToString("yyyy-MM-dd"), ["IsActive"] = "true", ["LastUpdated"] = DateTime.Today.ToString("yyyy-MM-dd") }; return View("~/Views/Crud/Form.cshtml", vm); }

    [HttpPost("create")]
    public async Task<IActionResult> CreatePost(string slug, [FromServices] KrushiMitra.Web.Services.VisitNotifier notify, [FromServices] Microsoft.AspNetCore.Identity.UserManager<KrushiMitra.Domain.Entities.AppUser> users)
    {
        var (spec, fail) = await Resolve(slug, "Add"); if (fail != null) return fail;
        var form = Request.Form.ToDictionary(k => k.Key, k => k.Value.ToString());
        var errors = await spec!.SaveAsync(db, null, form);
        if (errors.Count == 0)
        {
            if (slug == "tickets") // a new support ticket reaches the administrator
                foreach (var tenant in (await users.GetUsersInRoleAsync(KrushiMitra.Domain.Common.Roles.SuperAdmin)).Select(u => u.TenantId).Distinct())
                    await notify.NotifyAsync(tenant, $"act:newticket:{Guid.NewGuid():N}", "Push.Ticket", form.GetValueOrDefault("Subject", ""));
            TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index), new { slug });
        }
        var vm = await Vm(spec); vm.Values = form; vm.Errors = errors; return View("~/Views/Crud/Form.cshtml", vm);
    }

    [HttpGet("edit/{id:guid}")]
    public async Task<IActionResult> Edit(string slug, Guid id)
    {
        var (spec, fail) = await Resolve(slug, "Edit"); if (fail != null) return fail;
        var row = await spec!.GetAsync(db, id); if (row == null) return NotFound();
        var vm = await Vm(spec); vm.Values = row; vm.Id = id; return View("~/Views/Crud/Form.cshtml", vm);
    }

    [HttpPost("edit/{id:guid}")]
    public async Task<IActionResult> EditPost(string slug, Guid id)
    {
        var (spec, fail) = await Resolve(slug, "Edit"); if (fail != null) return fail;
        var form = Request.Form.ToDictionary(k => k.Key, k => k.Value.ToString());
        var errors = await spec!.SaveAsync(db, id, form);
        if (errors.ContainsKey("")) return NotFound();
        if (errors.Count == 0) { TempData["ok"] = "Common.Saved"; return RedirectToAction(nameof(Index), new { slug }); }
        var vm = await Vm(spec); vm.Values = form; vm.Errors = errors; vm.Id = id; return View("~/Views/Crud/Form.cshtml", vm);
    }

    [HttpPost("delete/{id:guid}")]
    public async Task<IActionResult> Delete(string slug, Guid id)
    {
        var (spec, fail) = await Resolve(slug, "Delete"); if (fail != null) return fail;
        return await spec!.DeleteAsync(db, id) ? RedirectToAction(nameof(Index), new { slug }) : NotFound();
    }
}
