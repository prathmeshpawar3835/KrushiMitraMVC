using System.Text;
using KrushiMitra.Application.Calculators;
using KrushiMitra.Domain.Common;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Controllers;

public record CropPnl(string Crop, string Plot, decimal Acres, decimal NetKg, ProfitResult R);

[Authorize]
public class ReportsController(AppDbContext db) : Controller
{
    async Task<List<CropPnl>> Build()
    {
        var crops = await db.Crops.AsNoTracking().Include(c => c.CropMaster).Include(c => c.Plot).ToListAsync();
        var tx = await db.FinanceTransactions.AsNoTracking().Where(t => t.CropId != null).GroupBy(t => new { t.CropId, t.Type }).Select(g => new { g.Key.CropId, g.Key.Type, Sum = g.Sum(x => x.Amount) }).ToListAsync();
        var hv = await db.HarvestRecords.AsNoTracking().GroupBy(h => h.CropId).Select(g => new { CropId = g.Key, Net = g.Sum(x => x.QuantityKg - x.DamagedKg - x.WastageKg) }).ToListAsync();
        return crops.Select(c =>
        {
            var e = tx.Where(t => t.CropId == c.Id && t.Type == TransactionType.Expense).Sum(t => t.Sum);
            var i = tx.Where(t => t.CropId == c.Id && t.Type == TransactionType.Income).Sum(t => t.Sum);
            var kg = hv.FirstOrDefault(h => h.CropId == c.Id)?.Net ?? 0;
            var acres = c.Plot?.AreaAcres ?? 0;
            return new CropPnl((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch { "mr" => c.CropMaster?.NameMr, "hi" => c.CropMaster?.NameHi, _ => c.CropMaster?.NameEn }) ?? "", c.Plot?.Name ?? "", acres, kg, ProfitCalculator.Calculate(i, e, kg, acres));
        }).ToList();
    }

    [HasPermission(Modules.Reports, "View")] public async Task<IActionResult> Index() => View(await Build());

    [HasPermission(Modules.Reports, "Export")]
    public async Task<IActionResult> Csv()
    {
        var sb = new StringBuilder("Crop,Plot,Acres,NetKg,Revenue,Expenses,Profit,CostPerKg,CostPerQuintal,CostPerAcre,ProfitPerAcre,BreakEvenPerKg,RoiPercent\n");
        foreach (var r in await Build())
            sb.AppendLine(string.Join(",", new[] { Safe(r.Crop), Safe(r.Plot) }.Concat(new object[] { r.Acres, r.NetKg, r.R.Revenue, r.R.Expenses, r.R.Profit, r.R.CostPerKg, r.R.CostPerQuintal, r.R.CostPerAcre, r.R.ProfitPerAcre, r.R.BreakEvenPricePerKg, r.R.RoiPercent }.Select(x => Convert.ToString(x, System.Globalization.CultureInfo.InvariantCulture)!))));
        return File(new UTF8Encoding(true).GetBytes(sb.ToString()), "text/csv; charset=utf-8", "profit-loss.csv");
    }
    // Guard against CSV/Excel formula injection
    static string Safe(string s) { s = s.Replace("\"", "\"\""); if (s.Length > 0 && "=+-@".Contains(s[0])) s = "'" + s; return $"\"{s}\""; }
}
