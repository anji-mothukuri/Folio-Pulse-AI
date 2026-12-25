using FolioPulse.AI.Core.Interfaces;
using FolioPulse.AI.Core.Models;
using FolioPulse.AI.Core.Services;
using FolioPulse.AI.Agents.Services;

namespace FolioPulse.AI.Agents.Specialists;

public sealed class PortfolioReviewAgent : IPortfolioTabAgent
{
    private readonly IPortfolioCalculator _calculator;
    private readonly IAgentChatService _chatService;

    public PortfolioReviewAgent()
        : this(new PortfolioCalculator(), new DeterministicAgentChatService())
    {
    }

    public PortfolioReviewAgent(IPortfolioCalculator calculator)
        : this(calculator, new DeterministicAgentChatService())
    {
    }

    public PortfolioReviewAgent(
        IPortfolioCalculator calculator,
        IAgentChatService chatService)
    {
        _calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
        _chatService = chatService ?? throw new ArgumentNullException(nameof(chatService));
    }

    public string TabName => "PortfolioReview";

    public async Task<AgentTabOutput> AnalyzeAsync(
        PortfolioReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var analysis = _calculator.Analyze(request);

        IReadOnlyList<string> points =
        [
            $"The portfolio contains {request.Holdings.Count} holdings valued at {_calculator.FormatInr(analysis.TotalMarketValue)}.",
            $"The largest position is {analysis.LargestPosition.Ticker} at {analysis.LargestPosition.WeightPct.ToString("0.0")}%.",
            $"The preferred model is {request.PortfolioModel.ToLowerInvariant()}.",
            $"The investment scope is {request.InvestmentScope}.",
            $"{analysis.StcgCount} holding(s) are in the STCG bucket.",
            $"{analysis.LtcgCount} holding(s) are in the LTCG bucket.",
            $"The selected income-tax slab is {request.IncomeTaxSlab}.",
            $"The maximum stock weight is {request.MaxStockWeightPct.ToString("0")}%.",
            $"The maximum sector weight is {request.MaxSectorWeightPct.ToString("0")}%.",
            $"{analysis.Sectors.Count(s => s.IsOverLimit)} sector(s) exceed the selected sector-weight limit."
        ];
        var generated = await _chatService.GeneratePointsAsync(
            "Portfolio Review Agent",
            "Write a concise factual portfolio review. Do not recommend protected or external holdings.",
            GroundingFacts.Serialize(new { request, analysis }),
            10,
            points,
            cancellationToken);
        return new AgentTabOutput(TabName, generated);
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

    internal static int SectorOverLimit(PortfolioReviewRequest request)
    {
        var total = request.Holdings.Sum(h => h.Quantity * h.CurrentPrice);
        if (total <= 0m)
            return 0;

        return request.Holdings
            .GroupBy(h => h.Sector, StringComparer.OrdinalIgnoreCase)
            .Count(group =>
                group.Sum(h => h.Quantity * h.CurrentPrice) / total * 100m >
                request.MaxSectorWeightPct);
    }

    internal static string FormatInr(decimal value)
    {
        if (value >= 100000m)
            return $"₹{(value / 100000m).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}L";

        return $"₹{value.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("en-IN"))}";
    }
}

public sealed class RebalanceAgent : IPortfolioTabAgent
{
    private readonly IPortfolioCalculator _calculator;
    private readonly IAgentChatService _chatService;

    public RebalanceAgent()
        : this(new PortfolioCalculator(), new DeterministicAgentChatService())
    {
    }

    public RebalanceAgent(IPortfolioCalculator calculator)
        : this(calculator, new DeterministicAgentChatService())
    {
    }

    public RebalanceAgent(
        IPortfolioCalculator calculator,
        IAgentChatService chatService)
    {
        _calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
        _chatService = chatService ?? throw new ArgumentNullException(nameof(chatService));
    }

    public string TabName => "Rebalance";

    public async Task<AgentTabOutput> AnalyzeAsync(
        PortfolioReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var analysis = _calculator.Analyze(request);
        var candidates = analysis.StockConcentration.Count(h => h.IsOverLimit);
        var overLimitTickers = analysis.StockConcentration
            .Where(h => h.IsOverLimit)
            .Select(h => h.Ticker)
            .ToList();
        var concentrationFinding = overLimitTickers.Count == 0
            ? "No verified holding currently exceeds the selected stock-weight limit."
            : $"Over-limit holdings: {string.Join(", ", overLimitTickers)}.";

        IReadOnlyList<string> points =
        [
            $"{candidates} holding(s) exceed the selected stock-weight limit.",
            concentrationFinding,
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
        var generated = await _chatService.GeneratePointsAsync(
            "Rebalance Agent",
            "Write only concentration-aware rebalance findings. Do not recommend leverage, margin, naked options, or a ticker outside the verified scope.",
            GroundingFacts.Serialize(new { request, analysis }),
            10,
            points,
            cancellationToken);
        return new AgentTabOutput(TabName, generated);
    }
}

public sealed class AdditionalInvestmentAgent : IPortfolioTabAgent
{
    private readonly IPortfolioCalculator _calculator;
    private readonly IAgentChatService _chatService;

    public AdditionalInvestmentAgent()
        : this(new PortfolioCalculator(), new DeterministicAgentChatService())
    {
    }

    public AdditionalInvestmentAgent(IPortfolioCalculator calculator)
        : this(calculator, new DeterministicAgentChatService())
    {
    }

    public AdditionalInvestmentAgent(
        IPortfolioCalculator calculator,
        IAgentChatService chatService)
    {
        _calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
        _chatService = chatService ?? throw new ArgumentNullException(nameof(chatService));
    }

    public string TabName => "AdditionalInvestments";

    public async Task<AgentTabOutput> AnalyzeAsync(
        PortfolioReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var analysis = _calculator.Analyze(request);
        var overLimitSectors = analysis.Sectors
            .Where(s => s.IsOverLimit)
            .Select(s => s.Sector)
            .ToList();
        var sectorFinding = overLimitSectors.Count == 0
            ? "No sector currently exceeds the selected sector-weight limit."
            : $"Current sector concentration requires review: {string.Join(", ", overLimitSectors)}.";
        IReadOnlyList<string> points =
        [
            $"Screen additional ideas only within {request.InvestmentScope}.",
            $"Match candidates to the {request.PortfolioModel.ToLowerInvariant()} allocation objective.",
            "Compare valuations before suggesting incremental purchases.",
            "Favor diversification across sectors and avoid duplicate exposures.",
            "Check whether a candidate would exceed the stock concentration limit.",
            $"Use the {request.MaxStockWeightPct.ToString("0")}% stock cap as a guardrail.",
            sectorFinding,
            $"Keep sector allocations below the {request.MaxSectorWeightPct.ToString("0")}%; {analysis.Sectors.Count(s => s.IsOverLimit)} sector(s) currently require correction.",
            "Prefer staged investments rather than one concentrated entry.",
            "Review liquidity and trading volume for shortlisted companies.",
            "Present proposals as educational and do not guarantee returns."
        ];
        var generated = await _chatService.GeneratePointsAsync(
            "Additional Investment Agent",
            "Write investment-scope and concentration findings only. Do not invent holdings or market prices outside the supplied index scope.",
            GroundingFacts.Serialize(new { request, analysis }),
            10,
            points,
            cancellationToken);
        return new AgentTabOutput(TabName, generated);
    }
}

public sealed class LtcgReviewAgent : IPortfolioTabAgent
{
    private readonly IPortfolioCalculator _calculator;
    private readonly IAgentChatService _chatService;

    public LtcgReviewAgent()
        : this(new PortfolioCalculator(), new DeterministicAgentChatService())
    {
    }

    public LtcgReviewAgent(IPortfolioCalculator calculator)
        : this(calculator, new DeterministicAgentChatService())
    {
    }

    public LtcgReviewAgent(
        IPortfolioCalculator calculator,
        IAgentChatService chatService)
    {
        _calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
        _chatService = chatService ?? throw new ArgumentNullException(nameof(chatService));
    }

    public string TabName => "LtcgReview";

    public async Task<AgentTabOutput> AnalyzeAsync(
        PortfolioReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var analysis = _calculator.Analyze(request);
        var nearLtcgTickers = analysis.Holdings
            .Where(h => h.IsNearLtcg)
            .Select(h => h.Ticker)
            .ToList();
        var nearBoundaryFinding = nearLtcgTickers.Count == 0
            ? "No portfolio holding is within 30 days of the 365-day LTCG boundary."
            : $"Near-LTCG holdings: {string.Join(", ", nearLtcgTickers)}.";

        IReadOnlyList<string> points =
        [
            $"{analysis.StcgCount} holding(s) are in the STCG bucket.",
            $"{analysis.LtcgCount} holding(s) are in the LTCG bucket.",
            $"{analysis.NearLtcgCount} holding(s) are within 30 days of the 365-day boundary.",
            nearBoundaryFinding,
            "Verify each buy date before calculating realized gains or losses.",
            $"Apply the selected {request.IncomeTaxSlab} only as a modeled liability range.",
            "Consider tax-loss harvesting separately from investment-quality decisions.",
            "Do not sell solely for tax reasons when it conflicts with strategy.",
            "Estimate STCG and LTCG outcomes for near-boundary holdings.",
            "Review proposed sales against stock and sector concentration limits.",
            "Seek a qualified tax professional for transaction-specific advice."
        ];
        var generated = await _chatService.GeneratePointsAsync(
            "LTCG Review Agent",
            "Write tax-bucket and holding-period findings using only the verified 365-day rule and 30-day near-boundary facts.",
            GroundingFacts.Serialize(new { request, analysis }),
            10,
            points,
            cancellationToken);
        return new AgentTabOutput(TabName, generated);
    }
}
