using FolioPulse.AI.Core.Models;

namespace FolioPulse.AI.Core.Services;

public static class PortfolioReviewRequestValidator
{
    public static void Validate(PortfolioReviewRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.AvailableCashForDeployment < 0m)
            throw new ArgumentException("Available cash for deployment cannot be negative.");
        var targets = request.TargetAllocation ?? new TargetAllocation();
        if (targets.LargeCapPct < 0m || targets.MidCapPct < 0m ||
            targets.SmallCapPct < 0m || targets.DebtAndGoldPct < 0m ||
            targets.LargeCapPct + targets.MidCapPct +
            targets.SmallCapPct + targets.DebtAndGoldPct != 100m)
            throw new ArgumentException("Target allocation percentages must be non-negative and sum to 100%.");

        if (request.Holdings.Count == 0)
            throw new ArgumentException("At least one holding is required.", nameof(request));

        foreach (var holding in request.Holdings)
        {
            if (string.IsNullOrWhiteSpace(holding.Ticker))
                throw new ArgumentException("Every holding requires a ticker.", nameof(request));
            if (string.IsNullOrWhiteSpace(holding.Sector))
                throw new ArgumentException("Every holding requires a sector.", nameof(request));
            if (holding.Quantity <= 0)
                throw new ArgumentException($"Quantity must be positive for {holding.Ticker}.", nameof(request));
            if (holding.AverageBuyPrice < 0m || holding.CurrentPrice < 0m)
                throw new ArgumentException($"Prices cannot be negative for {holding.Ticker}.", nameof(request));
        }

        if (request.MaxStockWeightPct is < 5m or > 30m)
            throw new ArgumentException("Max stock weight must be between 5% and 30%.", nameof(request));
        if (request.MaxSectorWeightPct is < 15m or > 40m)
            throw new ArgumentException("Max sector weight must be between 15% and 40%.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.InvestmentScope))
            throw new ArgumentException("Investment scope is required.", nameof(request));
    }
}
