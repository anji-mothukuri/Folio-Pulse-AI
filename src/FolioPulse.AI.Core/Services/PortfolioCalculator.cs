using System.Globalization;
using FolioPulse.AI.Core.Interfaces;
using FolioPulse.AI.Core.Models;

namespace FolioPulse.AI.Core.Services;

public sealed class PortfolioCalculator : IPortfolioCalculator
{
    public DeterministicAnalysisResult Analyze(
        PortfolioReviewRequest request,
        DateOnly? asOfDate = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        PortfolioReviewRequestValidator.Validate(request);

        var asOf = asOfDate ?? DateOnly.FromDateTime(DateTime.Today);
        var total = request.Holdings.Sum(h => h.Quantity * h.CurrentPrice);
        var harvestableLoss = request.Holdings
            .Where(h => h.CurrentPrice < h.AverageBuyPrice)
            .Sum(h => (h.AverageBuyPrice - h.CurrentPrice) * h.Quantity);

        var holdings = request.Holdings.Select(h =>
        {
            var marketValue = h.Quantity * h.CurrentPrice;
            var weight = total == 0m ? 0m : marketValue / total * 100m;
            var holdingDays = asOf.DayNumber - h.BuyDate.DayNumber;
            var taxBucket = holdingDays >= 365 ? "LTCG" : "STCG";
            var daysToLtcg = 365 - holdingDays;
            var near = daysToLtcg is > 0 and <= 30;

            return new HoldingAnalysis(
                h.Ticker,
                h.Sector,
                marketValue,
                weight,
                holdingDays,
                taxBucket,
                Math.Max(daysToLtcg, 0),
                near);
        }).ToList();

        var sectors = request.Holdings
            .GroupBy(h => h.Sector, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var value = group.Sum(h => h.Quantity * h.CurrentPrice);
                var weight = total == 0m ? 0m : value / total * 100m;
                return new SectorAnalysis(
                    group.Key,
                    value,
                    weight,
                    weight > request.MaxSectorWeightPct);
            })
            .OrderByDescending(s => s.WeightPct)
            .ToList();

        var stockConcentration = holdings
            .Select(h =>
            {
                var overLimit = h.WeightPct > request.MaxStockWeightPct;
                return new StockConcentrationAnalysis(
                    h.Ticker,
                    h.WeightPct,
                    overLimit,
                    overLimit ? "TRIM" : "HOLD");
            })
            .OrderByDescending(h => h.WeightPct)
            .ToList();

        var largest = holdings
            .OrderByDescending(h => h.MarketValue)
            .FirstOrDefault() ??
            new HoldingAnalysis("No position", "Other", 0m, 0m, 0, "N/A", 0, false);

        return new DeterministicAnalysisResult(
            total,
            harvestableLoss,
            largest,
            holdings,
            sectors,
            stockConcentration,
            holdings.Count(h => h.TaxBucket == "STCG"),
            holdings.Count(h => h.TaxBucket == "LTCG"),
            holdings.Count(h => h.IsNearLtcg));
    }

    public string FormatInr(decimal value)
    {
        if (value >= 100000m)
            return $"₹{(value / 100000m).ToString("0.00", CultureInfo.InvariantCulture)}L";

        return $"₹{value.ToString("N0", CultureInfo.GetCultureInfo("en-IN"))}";
    }
}
