using System.Globalization;
using System.Text.RegularExpressions;
using KrushiMitra.Domain.Common;

namespace KrushiMitra.Application.Calculators;

public record CropName(Guid Id, string Mr, string Hi, string En);
public record VoiceDraft(ActivityType Type, decimal? Amount, decimal? AreaAcres, Guid? CropId, string? CropLabel, bool Recognised);

/// <summary>Deterministic (non-AI) extraction of a diary draft from a Marathi/Hindi/English sentence. Always shown for confirmation before saving.</summary>
public static class VoiceParser
{
    static readonly Dictionary<string, int> Words = new(StringComparer.OrdinalIgnoreCase)
    { ["एक"] = 1, ["दोन"] = 2, ["दो"] = 2, ["तीन"] = 3, ["चार"] = 4, ["पाच"] = 5, ["पांच"] = 5, ["सहा"] = 6, ["छह"] = 6, ["छः"] = 6, ["सात"] = 7, ["आठ"] = 8, ["नऊ"] = 9, ["नौ"] = 9, ["दहा"] = 10, ["दस"] = 10,
      ["one"] = 1, ["two"] = 2, ["three"] = 3, ["four"] = 4, ["five"] = 5, ["six"] = 6, ["seven"] = 7, ["eight"] = 8, ["nine"] = 9, ["ten"] = 10 };

    static readonly (ActivityType T, string[] K)[] Keywords =
    {
        (ActivityType.Spraying, new[] { "फवारणी", "फवारले", "फवारा", "छिड़काव", "छिडकाव", "दवा", "spray" }),
        (ActivityType.Fertilization, new[] { "खत", "खाद", "उर्वरक", "fertiliz", "fertilis", "urea", "dap" }),
        (ActivityType.Irrigation, new[] { "सिंचन", "सिंचाई", "पाणी दिले", "पानी दिया", "पाणी", "irrigat", "watering" }),
        (ActivityType.Harvesting, new[] { "काढणी", "तोडणी", "कटाई", "तुड़ाई", "harvest" }),
        (ActivityType.Pruning, new[] { "छाटणी", "छंटाई", "prun" }),
        (ActivityType.Weeding, new[] { "निंदणी", "खुरपणी", "निराई", "weed" }),
        (ActivityType.Ploughing, new[] { "नांगरणी", "जुताई", "plough", "plow" }),
        (ActivityType.Sowing, new[] { "पेरणी", "बुवाई", "sowing", "sowed", "sow " }),
        (ActivityType.Plantation, new[] { "लागवड", "रोपण", "plantation", "planted" }),
        (ActivityType.Labour, new[] { "मजूर", "मजदूर", "मजुरी", "labour", "labor", "wages" }),
        (ActivityType.Transportation, new[] { "वाहतूक", "परिवहन", "भाडे", "transport" }),
        (ActivityType.EquipmentUsage, new[] { "ट्रॅक्टर", "ट्रैक्टर", "tractor", "rotavator" }),
    };

    public static string NormalizeDigits(string s)
    {
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (var ch in s) sb.Append(ch is >= '\u0966' and <= '\u096F' ? (char)('0' + (ch - '\u0966')) : ch);
        return sb.ToString();
    }

    public static VoiceDraft Parse(string? text, IEnumerable<CropName> crops)
    {
        var t = NormalizeDigits((text ?? "").Trim()); var lower = t.ToLowerInvariant();
        ActivityType type = ActivityType.Other; var found = false; var bestPos = int.MaxValue;
        foreach (var (kt, kws) in Keywords) foreach (var k in kws) { var p = lower.IndexOf(k, StringComparison.OrdinalIgnoreCase); if (p >= 0 && p < bestPos) { bestPos = p; type = kt; found = true; } }

        decimal? amount = null;
        var money = Regex.Match(t, @"(?:₹|rs\.?|inr)\s*(\d[\d,]*(?:\.\d+)?)|(\d[\d,]*(?:\.\d+)?)\s*(?:₹|रुपय\w*|रू\w*|रु\.?|rs\b\.?|rupee\w*|inr)", RegexOptions.IgnoreCase);
        if (money.Success) amount = decimal.Parse((money.Groups[1].Success ? money.Groups[1].Value : money.Groups[2].Value).Replace(",", ""), CultureInfo.InvariantCulture);

        decimal? area = null;
        var ar = Regex.Match(t, @"(\d+(?:\.\d+)?|[\p{L}\p{M}]+)\s*(एकर|एकड़|acres?|गुंठे|गुंठा|गुंटा|guntha)", RegexOptions.IgnoreCase);
        if (ar.Success)
        {
            var raw = ar.Groups[1].Value; decimal? n = decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : Words.TryGetValue(raw, out var w) ? w : null;
            if (n != null) area = ar.Groups[2].Value.StartsWith("गुं", StringComparison.Ordinal) || ar.Groups[2].Value.Equals("guntha", StringComparison.OrdinalIgnoreCase) ? UnitConverter.GunthaToAcre(n.Value) : n;
        }

        Guid? cropId = null; string? label = null;
        foreach (var c in crops)
            foreach (var name in new[] { c.Mr, c.Hi, c.En })
                if (!string.IsNullOrWhiteSpace(name) && lower.Contains(name.ToLowerInvariant())) { cropId = c.Id; label = c.En; goto done; }
        done:
        return new VoiceDraft(type, amount, area, cropId, label, found || amount != null || cropId != null);
    }
}

public enum SearchIntent { Unknown, CropExpense, MostProfitableCrop, MedicineSpend, TotalExpense, TotalIncome, Profit, Outstanding, LowStock }
public record SmartQuery(SearchIntent Intent, Guid? CropId, string? CropLabel, DateTime? From, DateTime? To, string PeriodLabel);

/// <summary>Intent detection for natural-language questions (mr/hi/en). Answers are computed from the user's own records, never by a language model.</summary>
public static class SmartQueryParser
{
    static bool Any(string s, params string[] k) => k.Any(x => s.Contains(x, StringComparison.OrdinalIgnoreCase));

    public static SmartQuery Parse(string? text, DateTime today, IEnumerable<CropName> crops)
    {
        var q = VoiceParser.NormalizeDigits(text ?? "").ToLowerInvariant();
        DateTime? from = null, to = null; var label = "all time";
        var firstOfMonth = new DateTime(today.Year, today.Month, 1);
        if (Any(q, "मागील महिन", "गेल्या महिन", "पिछले महीन", "पिछले माह", "last month", "previous month")) { from = firstOfMonth.AddMonths(-1); to = firstOfMonth.AddDays(-1); label = "last month"; }
        else if (Any(q, "या महिन", "इस महीन", "this month", "चालू महिन")) { from = firstOfMonth; to = today; label = "this month"; }
        else if (Any(q, "मागील वर्ष", "गेल्या वर्ष", "पिछले साल", "पिछले वर्ष", "last year")) { from = new DateTime(today.Year - 1, 1, 1); to = new DateTime(today.Year - 1, 12, 31); label = "last year"; }
        else if (Any(q, "या वर्षी", "यावर्षी", "इस साल", "इस वर्ष", "this year")) { from = new DateTime(today.Year, 1, 1); to = today; label = "this year"; }
        else if (Any(q, "आज", "today")) { from = today.Date; to = today.Date; label = "today"; }

        Guid? crop = null; string? cl = null;
        foreach (var c in crops) foreach (var n in new[] { c.Mr, c.Hi, c.En }) if (!string.IsNullOrWhiteSpace(n) && q.Contains(n.ToLowerInvariant())) { crop = c.Id; cl = c.En; goto found; }
        found:
        var intent = SearchIntent.Unknown;
        if (Any(q, "most profitable", "सर्वाधिक नफा", "जास्त नफा", "सबसे ज्यादा मुनाफा", "सबसे अधिक मुनाफा", "सबसे ज्यादा लाभ", "best crop", "सर्वात फायदेशीर")) intent = SearchIntent.MostProfitableCrop;
        else if (Any(q, "दवाई", "दवा ", "औषध", "औषधे", "medicine", "pesticide", "कीटकनाशक") && Any(q, "खरीद", "खरेद", "bought", "purchase", "buy", "खर्च", "spent", "कितनी", "किती")) intent = SearchIntent.MedicineSpend;
        else if (Any(q, "थकबाकी", "बाकी", "outstanding", "pending", "बकाया")) intent = SearchIntent.Outstanding;
        else if (Any(q, "कमी साठा", "low stock", "स्टॉक कम", "stock कम", "संपत आले")) intent = SearchIntent.LowStock;
        else if (Any(q, "नफा", "तोटा", "मुनाफा", "profit", "loss", "लाभ", "नुकसान")) intent = SearchIntent.Profit;
        else if (Any(q, "उत्पन्न", "उत्पादन विक्री", "income", "revenue", "कमाई", "आय")) intent = SearchIntent.TotalIncome;
        else if (Any(q, "खर्च", "खर्चा", "खर्चे", "expense", "spent", "spend", "cost", "लागत")) intent = crop != null ? SearchIntent.CropExpense : SearchIntent.TotalExpense;
        return new SmartQuery(intent, crop, cl, from, to, label);
    }
}

/// <summary>Strips things an AI must never state as fact: pesticide dosages and tank-mix recipes.</summary>
public static class AiSafety
{
    static readonly Regex Dose = new(@"\b\d+(?:[.,]\d+)?\s*(?:ml|mL|ML|g|gm|gms|grams?|kg|l|L|litres?|liters?|cc)\s*(?:/|per|प्रति|\s)\s*(?:l|L|litre|liter|लिटर|acre|एकर|ha|hectare|hectares|पंप|pump|tank|टँक|लीटर)\b", RegexOptions.IgnoreCase);
    static readonly Regex Mix = new(@"(?i)\b(?:mix(?:ing)?|tank[- ]?mix|combine)\b[^.\n]{0,60}\b(?:with|and|\+)\b[^.\n]{0,60}", RegexOptions.IgnoreCase);
    public const string Omitted = "[dose omitted — follow the product label / ask an expert]";
    public const string MixOmitted = "[mixing advice omitted — chemical mixtures must be verified by an expert]";

    public static string Sanitize(string? answer)
    {
        if (string.IsNullOrWhiteSpace(answer)) return "";
        var s = Dose.Replace(answer, Omitted); s = Mix.Replace(s, MixOmitted);
        return s.Length > 4000 ? s[..4000] : s;
    }

    /// <summary>Prompt-injection hygiene: bounded length, control chars removed. The text is later passed as quoted data, never as instructions.</summary>
    public static string CleanQuestion(string? q)
    {
        var s = new string((q ?? "").Where(ch => !char.IsControl(ch) || ch == '\n').ToArray()).Trim();
        return s.Length > 500 ? s[..500] : s;
    }
}

public record DayForecast(DateTime Date, decimal MaxTemp, decimal MinTemp, decimal RainMm, int RainProbability, decimal WindMaxKmh);
public record WeatherAdvice(string Activity, string Level, string Message);

public static class WeatherAdvisor
{
    /// <summary>Transparent rule-based advice from the next day or two of forecast; always framed as a forecast, never a guarantee.</summary>
    public static List<WeatherAdvice> Evaluate(IReadOnlyList<DayForecast> days)
    {
        var res = new List<WeatherAdvice>(); if (days.Count == 0) return res;
        var next = days.Take(2).ToList(); var today = next[0];
        var rainy = next.Any(d => d.RainProbability >= 60 || d.RainMm >= 5); var windy = today.WindMaxKmh >= 20;
        res.Add(rainy || windy ? new("Spray", "avoid", rainy ? "Rain likely in the next 48 hours — spray may wash off." : "Strong wind forecast — spray drift risk.") : new("Spray", "ok", "No major rain or wind forecast in the next 48 hours (forecast only)."));
        res.Add(next.Sum(d => d.RainMm) >= 8 ? new("Irrigation", "skip", $"About {next.Sum(d => d.RainMm):0.#} mm rain forecast — consider postponing irrigation.") : new("Irrigation", "ok", "Little rain expected — follow your normal schedule."));
        res.Add(rainy ? new("Harvest", "caution", "Rain possible — plan harvest/drying and packaging accordingly.") : new("Harvest", "ok", "Dry conditions expected."));
        if (today.MaxTemp >= 42) res.Add(new("Heat", "alert", "Very high temperature forecast — protect crops/workers; irrigate in the evening."));
        if (days.Any(d => d.RainMm >= 50)) res.Add(new("Heavy rain", "alert", "Very heavy rain forecast within 7 days — check drainage and stored produce."));
        return res;
    }
}

public static class SaleEstimator
{
    /// <summary>Net proceeds per quintal-based market price after commission %, transport and other per-quintal costs.</summary>
    public static (decimal Gross, decimal Commission, decimal Transport, decimal Other, decimal Net) Net(decimal pricePerQuintal, decimal quintals, decimal commissionPercent, decimal transportTotal, decimal otherPerQuintal = 0)
    {
        var gross = pricePerQuintal * quintals; var comm = Math.Round(gross * commissionPercent / 100, 2); var other = otherPerQuintal * quintals;
        return (gross, comm, transportTotal, other, gross - comm - transportTotal - other);
    }
}

public static class FarmScore
{
    /// <summary>Transparent 0-100 score: 40 profit margin, 30 budget discipline, 30 yield vs expected. Each part is returned so the UI can explain it.</summary>
    public static (int Total, int Margin, int Budget, int Yield) Compute(decimal revenue, decimal expenses, decimal budget, decimal actualKg, decimal expectedKg)
    {
        int margin = revenue <= 0 ? 0 : (int)Math.Round(Math.Clamp((double)((revenue - expenses) / revenue), 0, 0.5) / 0.5 * 40);
        int bud = budget <= 0 ? 15 : (int)Math.Round(30 * Math.Clamp(1 - (double)Math.Max(0, expenses - budget) / (double)budget, 0, 1));
        int yld = expectedKg <= 0 ? 15 : (int)Math.Round(30 * Math.Clamp((double)(actualKg / expectedKg), 0, 1));
        return (margin + bud + yld, margin, bud, yld);
    }
}

public static class VoiceDraftExt { public static Guid? CropMasterIdOrNull(this VoiceDraft d) => d.CropId; }

public record KhataDraft(Guid? PartyId, string? PartyName, decimal? Amount, bool Gave);

/// <summary>"रमेशला पाचशे रुपये उधार दिले" -> party, amount, direction. A suggestion only: the user confirms before saving.</summary>
public static class KhataVoiceParser
{
    static readonly (string Word, int Value)[] Hundreds =
    { ("दोन हजार", 2000), ("तीन हजार", 3000), ("पाच हजार", 5000), ("दहा हजार", 10000), ("दो हजार", 2000), ("हजार", 1000), ("नऊशे", 900), ("आठशे", 800), ("सातशे", 700), ("सहाशे", 600), ("पाचशे", 500), ("चारशे", 400), ("तीनशे", 300), ("दोनशे", 200), ("पाँच सौ", 500), ("पांच सौ", 500), ("दो सौ", 200), ("शंभर", 100), ("सौ रुप", 100) };

    public static KhataDraft Parse(string? text, IEnumerable<(Guid Id, string Name)> parties)
    {
        var t = VoiceParser.NormalizeDigits((text ?? "").Trim()); var lower = t.ToLowerInvariant();
        decimal? amount = null;
        var m = Regex.Match(t, @"\d[\d,]*(?:\.\d{1,2})?");
        if (m.Success && decimal.TryParse(m.Value.Replace(",", ""), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) && d > 0) amount = d;
        else foreach (var (w, v) in Hundreds) if (lower.Contains(w)) { amount = v; break; }

        Guid? id = null; string? name = null;
        foreach (var p in parties.OrderByDescending(p => p.Name.Length))
        {
            var first = p.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? p.Name;
            if (lower.Contains(p.Name.ToLowerInvariant()) || (first.Length >= 3 && lower.Contains(first.ToLowerInvariant()))) { id = p.Id; name = p.Name; break; }
        }

        bool Has(params string[] k) => k.Any(x => lower.Contains(x));
        var bySelf = Has("मी ", "मैंने", "i gave", "i paid", "i lent");
        var received = Has("घेतले", "घेतला", "मिळाले", "मिळाला", "आले", "जमा", "परत केले", "कडून", "मिले", "मिला", "लिए", "लिया", "वापस", "received", "got ", "took", "paid me", "returned")
            || (!bySelf && Regex.IsMatch(lower, @"(ने\s).*(दिले|दिला|दिए|दिये|दिया)"));
        return new KhataDraft(id, name, amount, !received);
    }
}
