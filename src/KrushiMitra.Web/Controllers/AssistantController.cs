using KrushiMitra.Application.Calculators;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace KrushiMitra.Web.Controllers;

[Authorize]
public class AssistantController(KrushiMitra.Persistence.AppDbContext db, KrushiMitra.Application.Abstractions.ICurrentUser me, AiOrchestrator ai, SmartSearch search, PlanService plans, AiProviderChain chain, IStringLocalizer<SharedResource> L) : Controller
{
    string Lang => System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

    [HasPermission(Modules2.Assistant, "View")]
    public async Task<IActionResult> Index()
    {
        ViewBag.History = await db.AiConversations.AsNoTracking().Where(c => c.UserId == (me.UserId ?? Guid.Empty)).OrderByDescending(c => c.CreatedAtUtc).Take(15).ToListAsync();
        var (u, l) = await ai.UsageAsync(); ViewBag.Used = u; ViewBag.Limit = l; return View();
    }

    [HttpPost, HasPermission(Modules2.Assistant, "Add")]
    public async Task<IActionResult> Ask(string question)
    {
        var a = await AnswerAndRememberAsync(question);
        if (!string.IsNullOrEmpty(a.Text))
        {
            TempData["Answer"] = a.Text; TempData["Source"] = a.Source;
        }
        else TempData["Notice"] = a.LimitReached ? "limit" : a.NotConfigured ? "notconfigured" : "empty";
        return RedirectToAction(nameof(Index));
    }

    async Task<AiAnswer> AnswerAndRememberAsync(string question)
    {
        var a = await ai.AskAsync(question, Lang, DateTime.Today, HttpContext.RequestAborted);
        if (!string.IsNullOrEmpty(a.Text))
        {
            db.AiConversations.Add(new AiConversation { UserId = me.UserId ?? Guid.Empty, Question = AiSafety.CleanQuestion(question), Answer = a.Text, Source = a.Source }); await db.SaveChangesAsync();
        }
        return a;
    }

    // ---- floating chat window: same rules and history as the assistant page, answered as JSON ----
    [HttpPost, HasPermission(Modules2.Assistant, "Add")]
    public async Task<IActionResult> Chat(string question)
    {
        var a = await AnswerAndRememberAsync(question ?? "");
        var text = !string.IsNullOrEmpty(a.Text) ? a.Text : L[a.LimitReached ? "Chat.Limit" : a.NotConfigured ? (chain.IsConfigured ? "Chat.Failed" : "Chat.NotConfigured") : "Chat.Empty"].Value;
        return Json(new { answer = text });
    }

    [HttpGet, HasPermission(Modules2.Assistant, "View")]
    public async Task<IActionResult> Recent()
    {
        var last = await db.AiConversations.AsNoTracking().Where(c => c.UserId == (me.UserId ?? Guid.Empty)).OrderByDescending(c => c.CreatedAtUtc).Take(6).Select(c => new { c.Question, c.Answer }).ToListAsync();
        last.Reverse(); return Json(last);
    }

    [HttpPost, HasPermission(Modules2.Assistant, "Delete")]
    public async Task<IActionResult> DeleteHistory()
    {
        foreach (var c in await db.AiConversations.Where(c => c.UserId == (me.UserId ?? Guid.Empty)).ToListAsync()) db.AiConversations.Remove(c);
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }

    // ---- Voice entry: parse only; the draft is confirmed on a form before anything is saved ----
    [HasPermission(Modules.Diary, "Add")]
    public async Task<IActionResult> Voice()
    {
        if (!await plans.HasFeatureAsync(me.TenantId, "Voice")) return RedirectToAction("Index", "Subscription");
        return View();
    }

    [HttpPost, HasPermission(Modules.Diary, "Add")]
    public async Task<IActionResult> Voice(string text)
    {
        if (!await plans.HasFeatureAsync(me.TenantId, "Voice")) return RedirectToAction("Index", "Subscription");
        var draft = VoiceParser.Parse(AiSafety.CleanQuestion(text), await search.CropNamesAsync());
        ViewBag.Text = text; ViewBag.Draft = draft;
        ViewBag.Crops = await db.Crops.AsNoTracking().Include(c => c.CropMaster).Where(c => c.IsActive).OrderBy(c => c.CropMaster!.NameEn).ToListAsync();
        return View();
    }

    // ---- Crop doctor ----
    [HasPermission(Modules2.Assistant, "View")] public IActionResult Doctor() => View();

    [HttpPost, HasPermission(Modules2.Assistant, "Add"), RequestSizeLimit(6_000_000)]
    public async Task<IActionResult> Doctor(IFormFile? photo, string? notes)
    {
        if (photo == null || photo.Length == 0 || photo.Length > 5_000_000) { ModelState.AddModelError("", "Choose a photo up to 5 MB."); return View(); }
        using var ms = new MemoryStream(); await photo.CopyToAsync(ms); var bytes = ms.ToArray();
        var mime = FileSniffer.ImageMime(bytes); if (mime == null) { ModelState.AddModelError("", "Only JPEG, PNG or WebP photos are accepted."); return View(); }
        var a = await ai.DiagnoseImageAsync(bytes, mime, notes ?? "", Lang, HttpContext.RequestAborted);
        ViewBag.Result = a; return View();
    }
}

/// <summary>Content sniffing by magic bytes; the client-supplied content type and extension are never trusted.</summary>
public static class FileSniffer
{
    public static string? ImageMime(byte[] b)
    {
        if (b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
        if (b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return "image/png";
        if (b.Length > 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return "image/webp";
        return null;
    }
    public static bool IsPdf(byte[] b) => b.Length > 4 && b[0] == '%' && b[1] == 'P' && b[2] == 'D' && b[3] == 'F';
}
