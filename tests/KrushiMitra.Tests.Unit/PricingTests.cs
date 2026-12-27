using KrushiMitra.Web.Controllers;

namespace KrushiMitra.Tests.Unit;

public class PricingTests
{
    [Fact] public void PricePerBaseUnitNormalisesLitresAndKg() { Assert.Equal(0.5m, PriceMath.PerBaseUnit(500, 1, "L")); Assert.Equal(1m, PriceMath.PerBaseUnit(100, 100, "ml")); Assert.Equal(0.25m, PriceMath.PerBaseUnit(250, 1, "kg")); }
    [Fact] public void PricePerBaseUnitZeroPackIsZero() => Assert.Equal(0, PriceMath.PerBaseUnit(100, 0, "ml"));
    [Fact] public void BookingHourlyRoundsUp() => Assert.Equal(1400, BookingMath.Amount(new DateTime(2027, 1, 1, 8, 0, 0), new DateTime(2027, 1, 1, 9, 30, 0), 700, 5000));
    [Fact] public void BookingMultiDayUsesDailyRate() => Assert.Equal(10000, BookingMath.Amount(new DateTime(2027, 1, 1, 8, 0, 0), new DateTime(2027, 1, 3, 8, 0, 0), 700, 5000));
    [Fact] public void BookingBackwardsIsZero() => Assert.Equal(0, BookingMath.Amount(DateTime.Today, DateTime.Today.AddHours(-1), 1, 1));
    [Fact] public void OverlapDetection()
    {
        var s = new DateTime(2027, 1, 1, 8, 0, 0); var e = s.AddHours(4);
        Assert.True(BookingMath.Overlaps(s, e, s.AddHours(3), s.AddHours(6)));
        Assert.False(BookingMath.Overlaps(s, e, e, e.AddHours(1))); // back-to-back is fine
    }
}
