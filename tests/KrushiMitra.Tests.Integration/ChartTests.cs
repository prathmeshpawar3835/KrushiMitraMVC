using KrushiMitra.Web.Services;
using static KrushiMitra.Tests.Integration.Kit;

namespace KrushiMitra.Tests.Integration;

public class ChartTests
{
    [Fact] public void SmallSlicesAreAddedUpAndEmptyOnesDropped()
    {
        var items = Enumerable.Range(1, 9).Select(i => ($"c{i}", (decimal)i)).Append(("zero", 0m)).Append(("minus", -5m)).ToList();
        var s = new PieChart("t", items).Slices("Other");
        Assert.Equal(6, s.Count); Assert.Equal(45m, s.Sum(x => x.Value)); Assert.Equal(("Other", 10m), s[^1]);
    }

    [Theory]
    [InlineData("farmer", "/")] [InlineData("farmer", "/Finance")] [InlineData("farmer", "/Reports")] [InlineData("farmer", "/Khata")] [InlineData("farmer", "/DoctorAccounts")]
    [InlineData("vet", "/Vets/Home")] [InlineData("vet", "/VetCare/Report")] [InlineData("admin@krushimitra.local", "/Admin")]
    public async Task PagesWithChartsOpen(string who, string url)
    {
        using var f = new AppFactory(); var c = await Login(f, who);
        var res = await c.GetAsync(url);
        Assert.True(res.IsSuccessStatusCode, $"{url}: {(int)res.StatusCode}");
        Assert.Contains("class=\"card chart\"", await res.Content.ReadAsStringAsync());
    }
}
