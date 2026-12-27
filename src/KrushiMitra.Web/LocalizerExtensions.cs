using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;

namespace KrushiMitra.Web;

/// <summary>Translated display text for enum values (resource key "Enum.{Name}"); stored values stay unchanged.</summary>
public static class LocalizerExtensions
{
    public static string E(this IStringLocalizer l, object? value)
    {
        if (value == null) return "";
        var r = l["Enum." + value];
        return r.ResourceNotFound ? value.ToString()! : r.Value;
    }

    public static IEnumerable<SelectListItem> EnumList<T>(this IStringLocalizer l, T? selected = null) where T : struct, Enum =>
        Enum.GetValues<T>().Select(v => new SelectListItem(l.E(v), v.ToString(), selected != null && v.Equals(selected.Value)));
}

public static class CropNameExtensions
{
    /// <summary>Crop name in the current UI language, falling back to English.</summary>
    public static string Local(this KrushiMitra.Domain.Entities.CropMaster? m)
    {
        if (m == null) return "";
        var n = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch { "mr" => m.NameMr, "hi" => m.NameHi, _ => m.NameEn };
        return string.IsNullOrWhiteSpace(n) ? m.NameEn : n;
    }
}
