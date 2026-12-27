using KrushiMitra.Application.Calculators;

namespace KrushiMitra.Tests.Unit;

public class KhataVoiceTests
{
    static readonly Guid Ramesh = Guid.NewGuid(), Suresh = Guid.NewGuid();
    static readonly (Guid, string)[] P = { (Ramesh, "रमेश जाधव"), (Suresh, "Suresh") };

    [Theory]
    [InlineData("रमेशला पाचशे रुपये उधार दिले", 500, true)]
    [InlineData("रमेशला ५०० रुपये उधार दिले", 500, true)]
    [InlineData("रमेशकडून 300 रुपये घेतले", 300, false)]
    [InlineData("रमेशने 200 रुपये दिले", 200, false)]
    [InlineData("रमेश कडून दोन हजार मिळाले", 2000, false)]
    [InlineData("मैंने रमेश को 250 रुपये दिए", 250, true)]
    public void MarathiAndHindi(string text, int amount, bool gave)
    {
        var d = KhataVoiceParser.Parse(text, P); Assert.Equal(Ramesh, d.PartyId); Assert.Equal(amount, d.Amount); Assert.Equal(gave, d.Gave);
    }
    [Fact] public void English() { var d = KhataVoiceParser.Parse("Suresh returned 1,500", P); Assert.Equal(Suresh, d.PartyId); Assert.Equal(1500, d.Amount); Assert.False(d.Gave); }
    [Fact] public void UnknownPartyAndNoAmountAreLeftEmpty() { var d = KhataVoiceParser.Parse("नमस्कार", P); Assert.Null(d.PartyId); Assert.Null(d.Amount); }
}
