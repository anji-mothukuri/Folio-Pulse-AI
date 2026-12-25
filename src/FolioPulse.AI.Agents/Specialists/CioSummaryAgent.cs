using FolioPulse.AI.Core.Interfaces;
using FolioPulse.AI.Core.Models;

namespace FolioPulse.AI.Agents.Specialists;

internal sealed class CioSummaryAgent : ICioSummaryAgent
{
    public Task<AgentTabOutput> ConsolidateAsync(
        PortfolioReviewRequest request,
        IReadOnlyList<AgentTabOutput> specialistOutputs,
        CancellationToken cancellationToken = default)
    {
        var review = specialistOutputs.Single(o => o.TabName == "PortfolioReview");
        var rebalance = specialistOutputs.Single(o => o.TabName == "Rebalance");
        var investments = specialistOutputs.Single(o => o.TabName == "AdditionalInvestments");
        var ltcg = specialistOutputs.Single(o => o.TabName == "LtcgReview");

        var largest = PortfolioReviewAgent.Largest(request);
        IReadOnlyList<string> points =
        [
            $"The {request.PortfolioModel.ToLowerInvariant()} portfolio spans {request.InvestmentScope}.",
            $"The modeled portfolio value is {PortfolioReviewAgent.FormatInr(request.Holdings.Sum(h => h.Quantity * h.CurrentPrice))}.",
            $"The largest position is {largest.Ticker} at {largest.Weight.ToString("0.0")}%.",
            $"Protect stock weights from exceeding {request.MaxStockWeightPct.ToString("0")}%.",
            $"Protect sector weights from exceeding {request.MaxSectorWeightPct.ToString("0")}%.",
            rebalance.Points[0],
            rebalance.Points[1],
            rebalance.Points[2],
            investments.Points[0],
            investments.Points[1],
            investments.Points[6],
            ltcg.Points[0],
            ltcg.Points[1],
            ltcg.Points[2],
            $"Use {request.IncomeTaxSlab} as the modeled income-tax context.",
            "Separate tax optimization from the underlying investment quality decision.",
            "Avoid concentration increases in sectors already near their limit.",
            "Prefer staged trades and review transaction costs.",
            "Escalate material tax or compliance decisions to a qualified professional.",
            "Treat the complete summary as educational and not investment advice."
        ];
        return Task.FromResult(new AgentTabOutput("CioSummary", points));
    }
}
