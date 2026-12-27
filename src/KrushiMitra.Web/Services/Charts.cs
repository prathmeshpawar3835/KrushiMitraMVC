namespace KrushiMitra.Web.Services;

/// <summary>A round (pie) chart. Only positive values are drawn; beyond six slices the small ones are added up as one.</summary>
public record PieChart(string Title, List<(string Label, decimal Value)> Items, bool Money = true)
{
    public List<(string Label, decimal Value)> Slices(string other)
    {
        var s = Items.Where(i => i.Value > 0).OrderByDescending(i => i.Value).ToList();
        if (s.Count > 6) s = s.Take(5).Append((other, s.Skip(5).Sum(i => i.Value))).ToList();
        return s;
    }
}

/// <summary>Month-by-month columns, one or two series on the same scale.</summary>
public record BarChart(string Title, string First, string? Second, List<(string Label, decimal A, decimal B)> Items, bool Money = true);

public static class ChartData
{
    /// <summary>The last six months, oldest first, each with the totals of the rows that fall in it.</summary>
    public static List<(string Label, decimal A, decimal B)> SixMonths<T>(IReadOnlyCollection<T> rows, Func<T, DateTime> date, Func<T, decimal> a, Func<T, decimal> b, DateTime today) =>
        Enumerable.Range(0, 6).Select(i => today.AddMonths(i - 5)).Select(m =>
        {
            var month = rows.Where(r => date(r).Year == m.Year && date(r).Month == m.Month).ToList();
            return (m.ToString("MMM yy"), month.Sum(a), month.Sum(b));
        }).ToList();
}
