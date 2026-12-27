using KrushiMitra.Application.Calculators;
using KrushiMitra.Domain.Common;

namespace KrushiMitra.Tests.Unit;

public class IntelligenceTests
{
    static readonly Guid Pom = Guid.NewGuid(), Onion = Guid.NewGuid();
    static readonly CropName[] Crops = { new(Pom, "डाळिंब", "अनार", "Pomegranate"), new(Onion, "कांदा", "प्याज", "Onion") };

    [Fact] public void VoiceMarathiExampleFromSpec()
    {
        var d = VoiceParser.Parse("आज माझ्या दोन एकर डाळिंबाला 2500 रुपयांची फवारणी केली.", Crops);
        Assert.Equal(ActivityType.Spraying, d.Type); Assert.Equal(2500, d.Amount); Assert.Equal(2, d.AreaAcres); Assert.Equal(Pom, d.CropId);
    }
    [Fact] public void VoiceHindi() { var d = VoiceParser.Parse("मैंने आज तीन एकड़ प्याज में ₹1,800 का खाद डाला", Crops); Assert.Equal(ActivityType.Fertilization, d.Type); Assert.Equal(1800, d.Amount); Assert.Equal(3, d.AreaAcres); Assert.Equal(Onion, d.CropId); }
    [Fact] public void VoiceEnglish() { var d = VoiceParser.Parse("Sprayed onion on 2.5 acres, spent Rs 3200", Crops); Assert.Equal(ActivityType.Spraying, d.Type); Assert.Equal(3200, d.Amount); Assert.Equal(2.5m, d.AreaAcres); Assert.Equal(Onion, d.CropId); }
    [Fact] public void VoiceDevanagariDigitsAndGuntha() { var d = VoiceParser.Parse("२० गुंठे कांदा लागवड ५००० रुपये", Crops); Assert.Equal(0.5m, d.AreaAcres); Assert.Equal(5000, d.Amount); Assert.Equal(ActivityType.Plantation, d.Type); }
    [Fact] public void VoiceGarbageIsNotRecognised() { var d = VoiceParser.Parse("hello there", Crops); Assert.False(d.Recognised); Assert.Equal(ActivityType.Other, d.Type); Assert.Null(d.Amount); }

    static readonly DateTime Today = new(2026, 12, 18);
    [Fact] public void SearchLastMonthCropExpenseMarathi()
    {
        var q = SmartQueryParser.Parse("मागील महिन्यात डाळिंबावर किती खर्च झाला?", Today, Crops);
        Assert.Equal(SearchIntent.CropExpense, q.Intent); Assert.Equal(Pom, q.CropId); Assert.Equal(new DateTime(2026, 11, 1), q.From); Assert.Equal(new DateTime(2026, 11, 30), q.To);
    }
    [Fact] public void SearchMedicinePurchasedHindi() { var q = SmartQueryParser.Parse("मैंने पिछले महीने कितनी दवाई खरीदी?", Today, Crops); Assert.Equal(SearchIntent.MedicineSpend, q.Intent); Assert.Equal(new DateTime(2026, 11, 1), q.From); }
    [Fact] public void SearchMostProfitableEnglish() => Assert.Equal(SearchIntent.MostProfitableCrop, SmartQueryParser.Parse("Show my most profitable crop.", Today, Crops).Intent);
    [Fact] public void SearchUnknown() => Assert.Equal(SearchIntent.Unknown, SmartQueryParser.Parse("what is the capital of France", Today, Crops).Intent);
    [Fact] public void SearchThisYearTotal() { var q = SmartQueryParser.Parse("total expense this year", Today, Crops); Assert.Equal(SearchIntent.TotalExpense, q.Intent); Assert.Equal(new DateTime(2026, 1, 1), q.From); }

    [Theory]
    [InlineData("Use 2 ml/L of the product", true)] [InlineData("Apply 500 g per acre", true)] [InlineData("प्रति पंप 30 ml वापरा", false)]
    public void SanitizerRemovesDosages(string input, bool expectOmitted) { var o = AiSafety.Sanitize(input); Assert.Equal(expectOmitted, o.Contains("omitted")); if (expectOmitted) Assert.DoesNotContain("500 g", o); }
    [Fact] public void SanitizerRemovesTankMixAdvice() => Assert.Contains("mixing advice omitted", AiSafety.Sanitize("You can mix imidacloprid with mancozeb for better effect."));
    [Fact] public void SanitizerKeepsHarmlessText() => Assert.Equal("Water the plants in the evening.", AiSafety.Sanitize("Water the plants in the evening."));
    [Fact] public void QuestionCleanerBoundsAndStripsControlChars() { var c = AiSafety.CleanQuestion("hi\u0000\u0007" + new string('x', 900)); Assert.Equal(500, c.Length); Assert.DoesNotContain('\u0000', c); }

    [Fact] public void WeatherAdviceRainAvoidsSpray() { var a = WeatherAdvisor.Evaluate(new[] { new DayForecast(Today, 30, 20, 12, 80, 10) }); Assert.Equal("avoid", a.First(x => x.Activity == "Spray").Level); Assert.Equal("skip", a.First(x => x.Activity == "Irrigation").Level); }
    [Fact] public void WeatherAdviceDryIsOk() { var a = WeatherAdvisor.Evaluate(new[] { new DayForecast(Today, 30, 20, 0, 5, 8) }); Assert.Equal("ok", a.First(x => x.Activity == "Spray").Level); }
    [Fact] public void WeatherAdviceWindAvoidsSpray() => Assert.Equal("avoid", WeatherAdvisor.Evaluate(new[] { new DayForecast(Today, 30, 20, 0, 5, 25) }).First(x => x.Activity == "Spray").Level);
    [Fact] public void WeatherAdviceEmptyIsEmpty() => Assert.Empty(WeatherAdvisor.Evaluate(Array.Empty<DayForecast>()));

    [Fact] public void SaleEstimate() { var r = SaleEstimator.Net(2000, 10, 6, 500, 20); Assert.Equal(20000, r.Gross); Assert.Equal(1200, r.Commission); Assert.Equal(200, r.Other); Assert.Equal(18100, r.Net); }
    [Fact] public void FarmScoreIsTransparentAndBounded()
    {
        var s = FarmScore.Compute(revenue: 500000, expenses: 250000, budget: 300000, actualKg: 9000, expectedKg: 10000);
        Assert.Equal(40, s.Margin); Assert.Equal(30, s.Budget); Assert.Equal(27, s.Yield); Assert.Equal(97, s.Total);
        var bad = FarmScore.Compute(0, 100, 50, 0, 100); Assert.InRange(bad.Total, 0, 100); Assert.Equal(0, bad.Margin);
    }
}
