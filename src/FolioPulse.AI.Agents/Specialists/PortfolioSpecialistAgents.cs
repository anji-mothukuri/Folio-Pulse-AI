using FolioPulse.AI.Core.Interfaces;
using FolioPulse.AI.Core.Models;

namespace FolioPulse.AI.Agents.Specialists;

internal sealed class PortfolioReviewAgent : IPortfolioTabAgent
{
    public string TabName => "PortfolioReview";

    public Task<AgentTabOutput> AnalyzeAsync(
        PortfolioReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var total = request.Holdings.Sum(h => h.Quantity * h.CurrentPrice);
        var largest = Largest(request);
        var stcg = StcgCount(request);

        IReadOnlyList<string> points =
        [
            $"The portfolio contains {request.Holdings.Count} holdings valued at {FormatInr(total)}.",
            $"The largest position is {largest.Ticker} at {largest.Weight.ToString("0.0")}%.",
            $"The preferred model is {request.PortfolioModel.ToLowerInvariant()}.",
            $"The investment scope is {request.InvestmentScope}.",
            $"{stcg} holding(s) are in the STCG bucket.",
            $"{request.Holdings.Count - stcg} holding(s) are in the LTCG bucket.",
            $"The selected income-tax slab is {request.IncomeTaxSlab}.",
            $"The maximum stock weight is {request.MaxStockWeightPct.ToString("0")}%.",
            $"The maximum sector weight is {request.MaxSectorWeightPct.ToString("0")}%.",
            "All conclusions are educational and require independent verification."
        ];
        return Task.FromResult(new AgentTabOutput(TabName, points));
    }

    internal static (string Ticker, decimal Weight) Largest(PortfolioReviewRequest request)
    {
        var total = request.Holdings.Sum(h => h.Quantity * h.CurrentPrice);
        if (total <= 0m || request.Holdings.Count == 0)
            return ("No position", 0m);

        var holding = request.Holdings.OrderByDescending(h => h.Quantity * h.CurrentPrice).First();
        return (holding.Ticker, holding.Quantity * holding.CurrentPrice / total * 100m);
    }

    internal static int StcgCount(PortfolioReviewRequest request)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return request.Holdings.Count(h => today.DayNumber - h.BuyDate.DayNumber < 365);
    }

    internal static string FormatInr(decimal value)
    {
        if (value >= 100000m)
            return $"₹{(value / 100000m).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}L";

        return $"₹{value.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("en-IN"))}";
    }
}

internal sealed class RebalanceAgent : IPortfolioTabAgent
{
    public string TabName => "Rebalance";

    public Task<AgentTabOutput> AnalyzeAsync(
        PortfolioReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var candidates = request.Holdings.Count(h =>
            h.Quantity * h.CurrentPrice /
            Math.Max(request.Holdings.Sum(x => x.Quantity * x.CurrentPrice), 1m) * 100m >
            request.MaxStockWeightPct);

        IReadOnlyList<string> points =
        [
            $"{candidates} holding(s) exceed the selected stock-weight limit.",
            "Prioritize trimming the largest concentration before adding new positions.",
            "Recheck sector limits after every proposed reduction.",
            "Avoid increasing exposure to an already concentrated stock.",
            "Phase large trims into smaller, tax-aware transactions.",
            $"Confirm revised weights against the {request.InvestmentScope} universe.",
            "Preserve liquidity for planned additional investments.",
            "Review transaction costs before acting on small weighting differences.",
            $"Validate changes against the {request.PortfolioModel.ToLowerInvariant()} allocation model.",
            "Document the target weight and reason for every rebalance."
        ];
        return Task.FromResult(new AgentTabOutput(TabName, points));
    }
}

internal sealed class AdditionalInvestmentAgent : IPortfolioTabAgent
{
    public string TabName => "AdditionalInvestments";

    public Task<AgentTabOutput> AnalyzeAsync(
        PortfolioReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> points =
        [
            $"Screen additional ideas only within {request.InvestmentScope}.",
            $"Match candidates to the {request.PortfolioModel.ToLowerInvariant()} allocation objective.",
            "Compare valuations before suggesting incremental purchases.",
            "Favor diversification across sectors and avoid duplicate exposures.",
            "Check whether a candidate would exceed the stock concentration limit.",
            $"Use the {request.MaxStockWeightPct.ToString("0")}% stock cap as a guardrail.",
            $"Keep sector allocations below the {request.MaxSectorWeightPct.ToString("0")}% limit.",
            "Prefer staged investments rather than one concentrated entry.",
            "Review liquidity and trading volume for shortlisted companies.",
            "Present proposals as educational and do not guarantee returns."
        ];
        return Task.FromResult(new AgentTabOutput(TabName, points));
    }
}

internal sealed class LtcgReviewAgent : IPortfolioTabAgent
{
    public string TabName => "LtcgReview";

    public Task<AgentTabOutput> AnalyzeAsync(
        PortfolioReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var near = request.Holdings.Count(h =>
        {
            var daysHeld = today.DayNumber - h.BuyDate.DayNumber;
            return daysHeld is >= 335 and < 365;
        });

        IReadOnlyList<string> points =
        [
            $"{PortfolioReviewAgent.StcgCount(request)} holding(s) are in the STCG bucket.",
            $"{request.Holdings.Count - PortfolioReviewAgent.StcgCount(request)} holding(s) are in the LTCG bucket.",
            $"{near} holding(s) are within 30 days of the 365-day boundary.",
            "Verify each buy date before calculating realized gains or losses.",
            $"Apply the selected {request.IncomeTaxSlab} only as a modeled liability range.",
            "Consider tax-loss harvesting separately from investment-quality decisions.",
            "Do not sell solely for tax reasons when it conflicts with strategy.",
            "Estimate STCG and LTCG outcomes for near-boundary holdings.",
            "Review proposed sales against stock and sector concentration limits.",
            "Seek a qualified tax professional for transaction-specific advice."
        ];
        return Task.FromResult(new AgentTabOutput(TabName, points));
    }
}
