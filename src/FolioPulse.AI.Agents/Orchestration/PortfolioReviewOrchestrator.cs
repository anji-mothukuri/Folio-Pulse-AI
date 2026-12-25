using FolioPulse.AI.Core.Interfaces;
using FolioPulse.AI.Core.Models;
using FolioPulse.AI.Agents.Specialists;
using FolioPulse.AI.Core.Services;
using FolioPulse.AI.Agents.Services;

namespace FolioPulse.AI.Agents.Orchestration;

public sealed class PortfolioReviewOrchestrator : IPortfolioReviewOrchestrator
{
    private readonly IPortfolioTabAgent[] _specialists;
    private readonly ICioSummaryAgent _cio;

    public PortfolioReviewOrchestrator()
        : this(
            new IPortfolioTabAgent[]
            {
                new PortfolioReviewAgent(new PortfolioCalculator()),
                new RebalanceAgent(new PortfolioCalculator()),
                new AdditionalInvestmentAgent(new PortfolioCalculator()),
                new LtcgReviewAgent(new PortfolioCalculator())
            },
            new CioSummaryAgent(new PortfolioCalculator()))
    {
    }

    public PortfolioReviewOrchestrator(IPortfolioCalculator calculator)
        : this(
            new IPortfolioTabAgent[]
            {
                new PortfolioReviewAgent(calculator, new DeterministicAgentChatService()),
                new RebalanceAgent(calculator, new DeterministicAgentChatService()),
                new AdditionalInvestmentAgent(calculator, new DeterministicAgentChatService()),
                new LtcgReviewAgent(calculator, new DeterministicAgentChatService())
            },
            new CioSummaryAgent(calculator, new DeterministicAgentChatService()))
    {
        ArgumentNullException.ThrowIfNull(calculator);
    }

    public PortfolioReviewOrchestrator(
        IPortfolioCalculator calculator,
        IAgentChatService chatService)
        : this(
            new IPortfolioTabAgent[]
            {
                new PortfolioReviewAgent(calculator, chatService),
                new RebalanceAgent(calculator, chatService),
                new AdditionalInvestmentAgent(calculator, chatService),
                new LtcgReviewAgent(calculator, chatService)
            },
            new CioSummaryAgent(calculator, chatService))
    {
        ArgumentNullException.ThrowIfNull(calculator);
        ArgumentNullException.ThrowIfNull(chatService);
    }

    public PortfolioReviewOrchestrator(
        IReadOnlyCollection<IPortfolioTabAgent> specialists,
        ICioSummaryAgent cio)
    {
        ArgumentNullException.ThrowIfNull(specialists);
        ArgumentNullException.ThrowIfNull(cio);

        _specialists = specialists.ToArray();
        _cio = cio;
    }

    public async Task<PortfolioReviewResult> RunAsync(
        PortfolioReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        PortfolioReviewRequestValidator.Validate(request);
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
