using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Services;

/// <summary>One person's look of the app. Every value ends up inside a style block, so only the forms checked here are kept.</summary>
public record ThemeSettings(string Primary, string Side1, string Side2, string Background, string Card, string Text,
    string Font = "default", int Scale = 100, int Radius = 18, string Density = "normal", string Menu = "top", bool Motion = true,
    string Secondary = "#10B981", string Accent = "#F59E0B")
{
    public static readonly (string Key, ThemeSettings Theme)[] Presets =
    {
        ("Mati", new("#2F6B3A", "#6B3F1D", "#6B3F1D", "#FBF5EA", "#FFFDF8", "#3A2A1A", Radius: 20, Secondary: "#7A9A3B", Accent: "#D99A2B")),
        ("Emerald", new("#0F6B4F", "#0A3D2E", "#0A3D2E", "#F4F6F3", "#FFFFFF", "#17231F", Radius: 14, Secondary: "#1E8A64", Accent: "#F2B33D")),
        ("Midnight", new("#2563EB", "#0B1224", "#111B36", "#0B1020", "#151C30", "#E8EDF8", Secondary: "#60A5FA", Accent: "#FBBF24")),
        ("Earth", new("#7C4A21", "#5A3416", "#3C220E", "#FAF6EF", "#FFFDF9", "#2E2015", Secondary: "#A3A847", Accent: "#D97706")),
        ("Mint", new("#0F766E", "#115E59", "#134E4A", "#F5FBF9", "#FFFFFF", "#10302B", Secondary: "#2DD4BF", Accent: "#FB923C")),
        ("Royal", new("#14532D", "#14532D", "#0A2E19", "#FBFAF3", "#FFFFFF", "#1B2A1F", Secondary: "#22A35A", Accent: "#D4A017"))
    };
    public static readonly string[] Fonts = { "default", "system", "serif", "rounded" };
    public static readonly string[] Densities = { "compact", "normal", "spacious" };
    public static ThemeSettings Default => Presets[0].Theme;

    static bool Colour(string? c) => c != null && Regex.IsMatch(c, @"\A#[0-9a-fA-F]{6}\z");

    public bool IsValid => Colour(Primary) && Colour(Side1) && Colour(Side2) && Colour(Background) && Colour(Card) && Colour(Text) && Colour(Secondary) && Colour(Accent)
        && Fonts.Contains(Font) && Densities.Contains(Density) && Menu is "top" or "left" or "right" && Scale is >= 85 and <= 130 && Radius is >= 0 and <= 24;

    static double Luminance(string hex)
    {
        static double Part(string h) { var v = int.Parse(h, NumberStyles.HexNumber) / 255.0; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }
        return 0.2126 * Part(hex.Substring(1, 2)) + 0.7152 * Part(hex.Substring(3, 2)) + 0.0722 * Part(hex.Substring(5, 2));
    }

    /// <summary>Black or white, whichever can be read on the colour.</summary>
    public static string On(string hex) => Luminance(hex) > 0.18 ? "#111111" : "#ffffff";
    public bool Dark => Luminance(Background) < 0.18;

    public string FontStack => Font switch
    {
        "system" => "system-ui,\"Segoe UI\",Roboto,\"Nirmala UI\",sans-serif",
        "serif" => "Georgia,\"Noto Serif Devanagari\",\"Times New Roman\",serif",
        "rounded" => "\"Baloo 2\",\"Comic Sans MS\",\"Noto Sans Devanagari\",\"Nirmala UI\",sans-serif",
        _ => "\"Jakarta\",\"Devanagari\",\"Noto Sans Devanagari\",\"Nirmala UI\",system-ui,sans-serif"
    };

    public string Css => string.Join(";",
        $"--u-primary:{Primary}", $"--u-secondary:{Secondary}", $"--u-accent:{Accent}", $"--u-side1:{Side1}", $"--u-side2:{Side2}", $"--u-bg:{Background}", $"--u-card:{Card}", $"--u-text:{Text}",
        $"--u-onprimary:{On(Primary)}", $"--u-onside:{On(Side2)}", $"--u-font:{FontStack}",
        $"--u-scale:{(Scale / 100.0).ToString(CultureInfo.InvariantCulture)}", $"--u-radius:{Radius}px",
        $"--u-pad:{(Density == "compact" ? 10 : Density == "spacious" ? 24 : 16)}px");
}

/// <summary>Kept in AppSettings as "Theme:{userId}", so each user has their own.</summary>
public class ThemeStore(AppDbContext db)
{
    static string Key(Guid user) => $"Theme:{user:N}";

    public async Task<ThemeSettings?> GetAsync(Guid? user)
    {
        if (user == null) return null;
        var key = Key(user.Value);
        var json = await db.AppSettings.AsNoTracking().Where(s => s.Key == key).Select(s => s.Value).FirstOrDefaultAsync();
        if (json == null) return null;
        try { var t = JsonSerializer.Deserialize<ThemeSettings>(json); return t?.IsValid == true ? t : null; }
        catch (JsonException) { return null; }
    }

    public async Task SaveAsync(Guid user, ThemeSettings? theme)
    {
        var key = Key(user);
        var row = await db.AppSettings.FirstOrDefaultAsync(s => s.Key == key);
        if (theme == null) { if (row != null) { db.AppSettings.Remove(row); await db.SaveChangesAsync(); } return; }
        if (row == null) db.AppSettings.Add(row = new AppSetting { Key = key });
        row.Value = JsonSerializer.Serialize(theme);
        await db.SaveChangesAsync();
    }
}
