using FolioPulse.AI.Core.Interfaces;
using FolioPulse.AI.Core.Models;
using FolioPulse.AI.Agents.Specialists;

namespace FolioPulse.AI.Agents.Orchestration;

public sealed class PortfolioReviewOrchestrator : IPortfolioReviewOrchestrator
{
    private readonly IPortfolioTabAgent[] _specialists;
    private readonly ICioSummaryAgent _cio;

    public PortfolioReviewOrchestrator()
    {
        _specialists =
        [
            new PortfolioReviewAgent(),
            new RebalanceAgent(),
            new AdditionalInvestmentAgent(),
            new LtcgReviewAgent()
        ];
        _cio = new CioSummaryAgent();
    }

    public async Task<PortfolioReviewResult> RunAsync(
        PortfolioReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var tasks = _specialists.Select(agent =>
            agent.AnalyzeAsync(request, cancellationToken));
        var outputs = await Task.WhenAll(tasks).ConfigureAwait(false);

        var review = outputs.Single(o => o.TabName == "PortfolioReview");
        var rebalance = outputs.Single(o => o.TabName == "Rebalance");
        var investments = outputs.Single(o => o.TabName == "AdditionalInvestments");
        var ltcg = outputs.Single(o => o.TabName == "LtcgReview");
        var cio = await _cio.ConsolidateAsync(request, outputs, cancellationToken).ConfigureAwait(false);

        return new PortfolioReviewResult(review, rebalance, investments, ltcg, cio);
    }
}
