using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Services;

/// <summary>
/// Choices every account has from the first day, so nobody has to type them in before a form will work.
/// Names only: no dose or advice. Something of the user's own is created only when they actually pick a ready choice.
/// </summary>
public static class ReadyLists
{
    static readonly string[] Sprays = { "Neem oil", "Sulphur 80% WDG", "Mancozeb 75% WP", "Copper oxychloride 50% WP", "Carbendazim 50% WP", "Hexaconazole 5% EC", "Azoxystrobin 23% SC", "Metalaxyl + Mancozeb",
        "Imidacloprid 17.8% SL", "Thiamethoxam 25% WG", "Emamectin benzoate 5% SG", "Chlorantraniliprole 18.5% SC", "Lambda-cyhalothrin 5% EC", "Spinosad 45% SC", "Trichoderma viride", "Pseudomonas fluorescens" };
    static readonly string[] Fertilizers = { "युरिया (Urea)", "डीएपी (DAP)", "पोटॅश (MOP)", "सिंगल सुपर फॉस्फेट (SSP)", "10:26:26", "12:32:16", "19:19:19", "0:52:34", "13:0:45", "कॅल्शियम नायट्रेट", "मॅग्नेशियम सल्फेट", "झिंक सल्फेट", "बोरॉन",
        "शेणखत", "गांडूळ खत", "निंबोळी पेंड" };

    static readonly Dictionary<string, (string Mr, string Hi, string En)[]> Text = new()
    {
        ["rl-unit"] = new[] { ("kg", "kg", "kg"), ("g", "g", "g"), ("L", "L", "L"), ("ml", "ml", "ml"), ("पिशवी", "बोरी", "bag"), ("नग", "नग", "piece") },
        ["rl-season"] = new[] { ("खरीप", "खरीफ", "Kharif"), ("रब्बी", "रबी", "Rabi"), ("उन्हाळी", "गर्मी", "Summer"), ("मृग बहार", "मृग बहार", "Mrig bahar"), ("हस्त बहार", "हस्त बहार", "Hasta bahar"), ("अंबे बहार", "अंबे बहार", "Ambe bahar") },
        ["rl-stage"] = new[] { ("उगवण", "अंकुरण", "Germination"), ("वाढ", "वृद्धि", "Growth"), ("फुलोरा", "फूल", "Flowering"), ("फळधारणा", "फल लगना", "Fruiting"), ("पक्वता", "पकाव", "Ripening"), ("काढणी", "कटाई", "Harvest") },
        ["rl-soil"] = new[] { ("काळी", "काली", "Black"), ("तांबडी", "लाल", "Red"), ("मुरमाड", "पथरीली", "Gravelly"), ("गाळाची", "जलोढ़", "Alluvial"), ("वालुकामय", "रेतीली", "Sandy"), ("चिकण", "चिकनी", "Clay") },
        ["rl-water"] = new[] { ("विहीर", "कुआँ", "Well"), ("बोअरवेल", "बोरवेल", "Borewell"), ("शेततळे", "खेत तालाब", "Farm pond"), ("कालवा", "नहर", "Canal"), ("नदी", "नदी", "River"), ("पाऊस (कोरडवाहू)", "बारिश (असिंचित)", "Rainfed") },
        ["rl-pest"] = new[] { ("मावा", "माहू", "Aphids"), ("तुडतुडे", "फुदका", "Jassids"), ("पांढरी माशी", "सफेद मक्खी", "Whitefly"), ("फुलकिडे", "थ्रिप्स", "Thrips"), ("अळी", "इल्ली", "Caterpillar"), ("लाल कोळी", "लाल मकड़ी", "Red mite"),
            ("करपा", "झुलसा", "Blight"), ("भुरी", "भभूती रोग", "Powdery mildew"), ("तेल्या", "तेलिया", "Bacterial blight"), ("मर", "उकठा", "Wilt") },
        ["rl-grade"] = new[] { ("प्रत A", "ग्रेड A", "Grade A"), ("प्रत B", "ग्रेड B", "Grade B"), ("प्रत C", "ग्रेड C", "Grade C") },
        ["rl-breed"] = new[] { ("गीर", "गिर", "Gir"), ("साहिवाल", "साहीवाल", "Sahiwal"), ("खिलार", "खिलार", "Khillar"), ("होल्स्टीन (HF)", "होल्स्टीन (HF)", "Holstein Friesian"), ("जर्सी", "जर्सी", "Jersey"), ("मुऱ्हा", "मुर्रा", "Murrah"), ("पंढरपुरी", "पंढरपुरी", "Pandharpuri"), ("उस्मानाबादी शेळी", "उस्मानाबादी बकरी", "Osmanabadi goat"), ("संगमनेरी शेळी", "संगमनेरी बकरी", "Sangamneri goat") },
        ["rl-feed"] = new[] { ("सरकी पेंड", "बिनौला खली", "Cottonseed cake"), ("पशुखाद्य", "पशु आहार", "Cattle feed"), ("भुस्सा", "चोकर", "Bran"), ("मिनरल मिक्स्चर", "मिनरल मिक्सचर", "Mineral mixture"), ("चारा", "चारा", "Fodder"), ("मुरघास", "साइलेज", "Silage") }
    };

    public static IEnumerable<string> Options(string list)
    {
        var lang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        if (list == "rl-item") return Fertilizers.Concat(Sprays).Concat(Options("rl-feed"));
        return Text.TryGetValue(list, out var rows) ? rows.Select(r => lang == "hi" ? r.Hi : lang == "en" ? r.En : r.Mr) : Array.Empty<string>();
    }

    /// <summary>The ready list that suits a field of a generic module form, if there is one.</summary>
    public static string? For(string field) => field == "Breed" ? "rl-breed" : null;

    // the same name always gets the same id, so a ready product can sit in a dropdown beside the user's own stock
    public static Guid ProductId(string name) => new(MD5.HashData(Encoding.UTF8.GetBytes("ready:" + name)));
    public static IReadOnlyList<string> Products(InventoryCategory category) => category == InventoryCategory.Fertilizer ? Fertilizers : category == InventoryCategory.AgriProduct ? Sprays : Array.Empty<string>();

    static bool CanAddCrops(Controller c) => c.HttpContext.RequestServices.GetRequiredService<ICurrentUser>().HasPermission(Modules.Crops, "Add");

    /// <summary>The id is one of the user's crops, or a ready crop they are allowed to start using.</summary>
    public static async Task<bool> CropOkAsync(this Controller c, AppDbContext db, Guid id) =>
        await db.Crops.AnyAsync(x => x.Id == id) || (CanAddCrops(c) && await db.CropMasters.AnyAsync(x => x.Id == id));

    /// <summary>Call after the form has passed its checks. A ready crop becomes the user's own; it is saved with the record that uses it.</summary>
    public static async Task<Guid> UseCropAsync(AppDbContext db, Guid id)
    {
        if (await db.Crops.AnyAsync(x => x.Id == id)) return id;
        var mine = await db.Crops.Where(x => x.CropMasterId == id && x.IsActive).Select(x => (Guid?)x.Id).FirstOrDefaultAsync();
        if (mine != null) return mine.Value;
        var crop = new Crop { CropMasterId = id, PlotId = await UsePlotAsync(db, Guid.Empty) };
        db.Crops.Add(crop);
        return crop.Id;
    }

    /// <summary>Guid.Empty stands for "my farm": the first plot there is, or a new one.</summary>
    public static async Task<Guid> UsePlotAsync(AppDbContext db, Guid id)
    {
        if (id != Guid.Empty) return id;
        var first = await db.Plots.OrderBy(p => p.CreatedAtUtc).Select(p => (Guid?)p.Id).FirstOrDefaultAsync();
        if (first != null) return first.Value;
        var lang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var farm = new Farm { Name = lang == "en" ? "My farm" : lang == "hi" ? "मेरा खेत" : "माझं शेत" };
        var plot = new Plot { Farm = farm, FarmId = farm.Id, Name = lang == "en" ? "Main" : "मुख्य" };
        db.Farms.Add(farm); db.Plots.Add(plot);
        return plot.Id;
    }

    /// <summary>
    /// For a chosen product: null when it is ordinary stock (to be deducted). Otherwise the ready product, created if new,
    /// which the user has never stocked, so it is noted on the record without touching stock.
    /// </summary>
    public static async Task<InventoryItem?> UnstockedAsync(AppDbContext db, Guid id, InventoryCategory category)
    {
        var item = await db.InventoryItems.FirstOrDefaultAsync(i => i.Id == id);
        if (item == null)
        {
            var name = Products(category).FirstOrDefault(n => ProductId(n) == id);
            if (name == null) return null;
            item = await db.InventoryItems.FirstOrDefaultAsync(i => i.Name == name && i.Category == category);
            if (item == null) { db.InventoryItems.Add(item = new InventoryItem { Name = name, Category = category }); return item; }
        }
        return Products(category).Contains(item.Name) && !await db.StockMovements.AnyAsync(m => m.InventoryItemId == item.Id) ? item : null;
    }

    public static bool IsReadyProduct(Guid id, InventoryCategory category) => Products(category).Any(n => ProductId(n) == id);
}
