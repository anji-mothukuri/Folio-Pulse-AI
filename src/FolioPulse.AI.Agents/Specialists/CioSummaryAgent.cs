using FolioPulse.AI.Core.Interfaces;
using FolioPulse.AI.Core.Models;
using FolioPulse.AI.Core.Services;
using FolioPulse.AI.Agents.Services;

namespace FolioPulse.AI.Agents.Specialists;

public sealed class CioSummaryAgent : ICioSummaryAgent
{
    private readonly IPortfolioCalculator _calculator;
    private readonly IAgentChatService _chatService;

    public CioSummaryAgent()
        : this(new PortfolioCalculator(), new DeterministicAgentChatService())
    {
    }

    public CioSummaryAgent(IPortfolioCalculator calculator)
        : this(calculator, new DeterministicAgentChatService())
    {
    }

    public CioSummaryAgent(
        IPortfolioCalculator calculator,
        IAgentChatService chatService)
    {
        _calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
        _chatService = chatService ?? throw new ArgumentNullException(nameof(chatService));
    }

    public async Task<AgentTabOutput> ConsolidateAsync(
        PortfolioReviewRequest request,
        IReadOnlyList<AgentTabOutput> specialistOutputs,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var rebalance = specialistOutputs.Single(o => o.TabName == "Rebalance");
        var investments = specialistOutputs.Single(o => o.TabName == "AdditionalInvestments");
        var ltcg = specialistOutputs.Single(o => o.TabName == "LtcgReview");

        var analysis = _calculator.Analyze(request);
        var largest = analysis.LargestPosition;
        var points = new List<string>
        {
            $"The {request.PortfolioModel.ToLowerInvariant()} portfolio spans {request.InvestmentScope}.",
            $"The modeled portfolio value is {_calculator.FormatInr(analysis.TotalMarketValue)}.",
            $"The largest position is {largest.Ticker} at {largest.WeightPct.ToString("0.0")}%.",
            $"Protect stock weights from exceeding {request.MaxStockWeightPct.ToString("0")}%.",
            $"Protect sector weights from exceeding {request.MaxSectorWeightPct.ToString("0")}%.",
            $"Use {request.IncomeTaxSlab} as the modeled income-tax context."
        };
        points.AddRange(specialistOutputs
            .SelectMany(output => output.Points)
            .Where(point => !string.IsNullOrWhiteSpace(point))
            .Distinct(StringComparer.OrdinalIgnoreCase));
        points.Add("Treat the complete summary as educational and not investment advice.");
        points = points.Distinct(StringComparer.OrdinalIgnoreCase).Take(20).ToList();
        var generated = await _chatService.GeneratePointsAsync(
            "CIO Summary Agent",
            "Consolidate and review only the supplied specialist findings and verified Core facts. Resolve conflicts conservatively. Do not calculate or invent values.",
            GroundingFacts.Serialize(new
            {
                request,
                analysis,
                specialistOutputs
            }),
            20,
            points,
            cancellationToken);
        return new AgentTabOutput("CioSummary", generated);
    }
}
