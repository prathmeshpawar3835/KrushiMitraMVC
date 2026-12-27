namespace KrushiMitra.Application.Calculators;

public static class SprayCalculator
{
    public static decimal Total(decimal product, decimal labour, decimal equipment, decimal transport)
        => product + labour + equipment + transport;

    public static decimal PerAcre(decimal total, decimal acres) => acres <= 0 ? 0 : Math.Round(total / acres, 2);
}

public static class WageCalculator
{
    /// <summary>units = days (Daily), hours (Hourly) or pieces (PieceRate). Overtime paid at overtimeRate per hour.</summary>
    public static decimal Wage(decimal units, decimal rate, decimal overtimeHours = 0, decimal overtimeRate = 0)
        => Math.Round(units * rate + overtimeHours * overtimeRate, 2);
}

public static class HarvestCalculator
{
    public static decimal NetKg(decimal harvested, decimal damaged, decimal wastage) => Math.Max(0, harvested - damaged - wastage);
    public static decimal YieldPerAcre(decimal netKg, decimal acres) => acres <= 0 ? 0 : Math.Round(netKg / acres, 2);
}

public static class LoanCalculator
{
    /// <summary>Standard reducing-balance EMI.</summary>
    public static decimal Emi(decimal principal, decimal annualPercent, int months)
    {
        if (months <= 0) return 0;
        if (annualPercent <= 0) return Math.Round(principal / months, 2);
        var r = (double)annualPercent / 12 / 100;
        var p = (double)principal;
        var emi = p * r * Math.Pow(1 + r, months) / (Math.Pow(1 + r, months) - 1);
        return Math.Round((decimal)emi, 2);
    }

    public record Installment(int No, decimal Emi, decimal Interest, decimal PrincipalPart, decimal Balance);

    public static List<Installment> Schedule(decimal principal, decimal annualPercent, int months)
    {
        var list = new List<Installment>();
        var emi = Emi(principal, annualPercent, months);
        var bal = principal;
        var r = annualPercent / 12 / 100;
        for (var i = 1; i <= months; i++)
        {
            var interest = Math.Round(bal * r, 2);
            var pp = i == months ? bal : emi - interest;
            bal = Math.Round(bal - pp, 2);
            list.Add(new Installment(i, pp + interest, interest, pp, Math.Max(0, bal)));
        }
        return list;
    }
}

public record ProfitResult(decimal Revenue, decimal Expenses, decimal Profit, decimal MarginPercent,
    decimal CostPerKg, decimal CostPerQuintal, decimal CostPerAcre, decimal RevenuePerAcre, decimal ProfitPerAcre,
    decimal BreakEvenPricePerKg, decimal RoiPercent);

public static class ProfitCalculator
{
    public static ProfitResult Calculate(decimal revenue, decimal expenses, decimal netKg, decimal acres)
    {
        var profit = revenue - expenses;
        decimal Div(decimal a, decimal b) => b <= 0 ? 0 : Math.Round(a / b, 2);
        var costKg = Div(expenses, netKg);
        return new ProfitResult(revenue, expenses, profit, Div(profit * 100, revenue), costKg, costKg * 100,
            Div(expenses, acres), Div(revenue, acres), Div(profit, acres), costKg, Div(profit * 100, expenses));
    }
}

public static class UnitConverter
{
    public const decimal AcreToHectare = 0.404686m;
    public const decimal GunthaPerAcre = 40m;
    public static decimal GunthaToAcre(decimal g) => Math.Round(g / GunthaPerAcre, 4);
    public static decimal AcreToHectares(decimal a) => Math.Round(a * AcreToHectare, 4);
    public static decimal QuintalToKg(decimal q) => q * 100;
    public static decimal TonneToKg(decimal t) => t * 1000;
}
