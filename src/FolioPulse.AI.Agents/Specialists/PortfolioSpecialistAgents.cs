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
        var unrealized = request.Holdings
            .Select(h => new
            {
                h.Ticker,
                Pnl = (h.CurrentPrice - h.AverageBuyPrice) * h.Quantity
            })
            .OrderByDescending(h => h.Pnl)
            .ToList();
        var topWinners = unrealized.Take(3).Select(h => $"{h.Ticker} {FormatSignedInr(h.Pnl)}").ToList();
        var topLagging = unrealized.TakeLast(3).Reverse().Select(h => $"{h.Ticker} {FormatSignedInr(h.Pnl)}").ToList();
        var concentrationRisks = analysis.StockConcentration
            .Where(h => h.IsOverLimit)
            .OrderByDescending(h => h.WeightPct)
            .Take(3)
            .Select(h => $"{h.Ticker} at {h.WeightPct.ToString("0.0")}%, limit {request.MaxStockWeightPct.ToString("0")}%");
        var health = analysis.StockConcentration.Count(h => h.IsOverLimit) == 0 &&
                      analysis.Sectors.Count(s => s.IsOverLimit) == 0
            ? "Healthy"
            : "Needs attention";

        IReadOnlyList<string> points =
        [
            $"Portfolio health rating: {health}.",
            $"Invested market value: {_calculator.FormatInr(analysis.TotalMarketValue)} across {request.Holdings.Count} holdings.",
            $"Largest position: {analysis.LargestPosition.Ticker} at {analysis.LargestPosition.WeightPct.ToString("0.0")}%.",
            $"Top 3 concentration risks: {(concentrationRisks.Any() ? string.Join("; ", concentrationRisks) : "No holding exceeds the stock limit")}.",
            $"Top performers by unrealized P&L: {(topWinners.Count > 0 ? string.Join("; ", topWinners) : "No holdings")}.",
            $"Lagging holdings by unrealized P&L: {(topLagging.Count > 0 ? string.Join("; ", topLagging) : "No holdings")}.",
            $"Sector skew: {string.Join("; ", analysis.Sectors.OrderByDescending(s => s.WeightPct).Take(3).Select(s => $"{s.Sector} {s.WeightPct.ToString("0.0")}%"))}.",
            $"Risk alignment: {request.PortfolioModel} model within {request.InvestmentScope} scope.",
            $"Stock concentration guardrail: {request.MaxStockWeightPct.ToString("0")}%; sector guardrail: {request.MaxSectorWeightPct.ToString("0")}%.",
            "No buy or sell order is recommended by this diagnostic review."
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

    internal static string FormatSignedInr(decimal value)
    {
        var sign = value >= 0m ? "+" : "-";
        return $"{sign}{FormatInr(Math.Abs(value))}";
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
        var targets = request.TargetAllocation ?? new TargetAllocation();
        var total = analysis.TotalMarketValue;
        var drift = AssetBuckets(request, analysis).Select(bucket =>
        {
            var actualPct = total == 0m ? 0m : bucket.Value / total * 100m;
            var targetPct = TargetsFor(bucket.Name, targets);
            var driftPct = actualPct - targetPct;
            var transfer = total * driftPct / 100m;
            return new
            {
                bucket.Name,
                ActualPct = actualPct,
                TargetPct = targetPct,
                DriftPct = driftPct,
                Amount = transfer
            };
        }).ToList();
        var trims = drift.Where(d => d.DriftPct > 5m).ToList();
        var additions = drift.Where(d => d.DriftPct < -5m).ToList();
        var totalTrims = trims.Sum(d => d.Amount);
        var totalAdditions = additions.Sum(d => -d.Amount);
        var driftLines = drift.Select(d =>
            $"{d.Name}: actual {d.ActualPct.ToString("0.0")}%, target {d.TargetPct.ToString("0.0")}%, drift {(d.DriftPct >= 0m ? "+" : "")}{d.DriftPct.ToString("0.0")}%, action {(d.DriftPct > 5m ? $"trim {_calculator.FormatInr(d.Amount)}" : d.DriftPct < -5m ? $"shift {_calculator.FormatInr(-d.Amount)}" : "no action")}");

        IReadOnlyList<string> points =
        [
            "Existing-capital drift analysis only; available cash is excluded.",
            ..driftLines,
            $"Total trims: {_calculator.FormatInr(totalTrims)}.",
            $"Total additions: {_calculator.FormatInr(totalAdditions)}.",
            $"Net-zero balance: {(Math.Abs(totalTrims - totalAdditions) < 0.01m ? "PASS" : "FAIL")}.",
            "Actions remain within the existing portfolio and do not sell for tax reasons.",
            "No external cash deployment or future-price prediction is included."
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

    internal static IReadOnlyList<(string Name, decimal Value)> AssetBuckets(
        PortfolioReviewRequest request,
        DeterministicAnalysisResult analysis)
    {
        var buckets = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            ["LargeCap"] = 0m,
            ["MidCap"] = 0m,
            ["SmallCap"] = 0m,
            ["DebtAndGold"] = 0m
        };

        foreach (var holding in request.Holdings)
        {
            var marketValue = holding.Quantity * holding.CurrentPrice;
            var bucket = AssetBucketFor(holding);
            buckets[bucket] += marketValue;
        }
        return buckets.Select(b => (b.Key, b.Value)).ToList();
    }

    private static string AssetBucketFor(PortfolioHolding holding)
    {
        var sector = holding.Sector.Trim();
        if (sector.Contains("Gold", StringComparison.OrdinalIgnoreCase) ||
            sector.Contains("Debt", StringComparison.OrdinalIgnoreCase) ||
            sector.Contains("Bond", StringComparison.OrdinalIgnoreCase) ||
            sector.Contains("Liquid", StringComparison.OrdinalIgnoreCase))
            return "DebtAndGold";
        if (sector.Contains("Small", StringComparison.OrdinalIgnoreCase) ||
            holding.Ticker.StartsWith("SMALL", StringComparison.OrdinalIgnoreCase))
            return "SmallCap";
        if (sector.Contains("Mid", StringComparison.OrdinalIgnoreCase))
            return "MidCap";
        return "LargeCap";
    }

    internal static decimal TargetsFor(string name, TargetAllocation targets) => name switch
    {
        "LargeCap" => targets.LargeCapPct,
        "MidCap" => targets.MidCapPct,
        "SmallCap" => targets.SmallCapPct,
        "DebtAndGold" => targets.DebtAndGoldPct,
        _ => 0m
    };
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
        var targets = request.TargetAllocation ?? new TargetAllocation();
        var totalInvested = analysis.TotalMarketValue;
        var projectedTotal = totalInvested + request.AvailableCashForDeployment;
        var buckets = RebalanceAgent.AssetBuckets(request, analysis);
        var gaps = buckets.Select(bucket =>
        {
            var actualPct = totalInvested == 0m ? 0m : bucket.Value / totalInvested * 100m;
            var targetPct = RebalanceAgent.TargetsFor(bucket.Name, targets);
            var targetProjectedValue = projectedTotal * targetPct / 100m;
            var allocation = Math.Max(0m, targetProjectedValue - bucket.Value);
            return new { bucket.Name, TargetPct = targetPct, Allocation = allocation };
        }).ToList();

        if (request.AvailableCashForDeployment == 0m)
        {
            IReadOnlyList<string> noCash =
            [
                "No cash available to deploy.",
                "No additional-investment allocation is proposed.",
                "Sum of fresh-cash allocation: ₹0.",
                "No existing position is sold and no tax-loss harvesting is performed."
            ];
            var noCashGenerated = await _chatService.GeneratePointsAsync(
                "Additional Investment Agent",
                "Return no-cash deployment state only. Do not invent trades or cash.",
                GroundingFacts.Serialize(new { request, analysis }),
                10,
                noCash,
                cancellationToken);
            return new AgentTabOutput(TabName, noCashGenerated);
        }

        var totalGap = gaps.Sum(g => g.Allocation);
        var cash = request.AvailableCashForDeployment;
        var allocatedCash = 0m;
        var allocations = gaps.Select((gap, index) =>
        {
            var amount = index == gaps.Count - 1
                ? cash - allocatedCash
                : totalGap == 0m
                    ? cash / gaps.Count
                    : Math.Min(cash - allocatedCash, gap.Allocation / totalGap * cash);
            allocatedCash += amount;
            return new { gap.Name, gap.TargetPct, Amount = amount };
        }).ToList();
        var cashLines = allocations.Select(a =>
            $"{a.Name}: {_calculator.FormatInr(a.Amount)} ({(cash == 0m ? 0m : a.Amount / cash * 100m).ToString("0.0")}%) toward {a.TargetPct.ToString("0.0")}% target");
        IReadOnlyList<string> points =
        [
            $"Available cash for deployment: {_calculator.FormatInr(cash)}.",
            ..cashLines,
            $"Cash allocation sum: {_calculator.FormatInr(allocations.Sum(a => a.Amount))}; equals available cash: {(allocations.Sum(a => a.Amount) == cash ? "PASS" : "FAIL")}.",
            "Fresh cash is allocated only to underweight target buckets.",
            "No existing winner is sold and no tax-loss harvesting is included.",
            "No allocation exceeds available cash."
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
        var asOfDate = DateOnly.FromDateTime(DateTime.Today);
        var stcg = request.Holdings
            .Where(h => asOfDate.DayNumber - h.BuyDate.DayNumber < 365)
            .Select(h => new
            {
                h.Ticker,
                Unrealized = (h.CurrentPrice - h.AverageBuyPrice) * h.Quantity,
                HoldingDays = asOfDate.DayNumber - h.BuyDate.DayNumber
            }).ToList();
        var ltcg = request.Holdings
            .Where(h => asOfDate.DayNumber - h.BuyDate.DayNumber >= 365)
            .Select(h => new
            {
                h.Ticker,
                Unrealized = (h.CurrentPrice - h.AverageBuyPrice) * h.Quantity,
                HoldingDays = asOfDate.DayNumber - h.BuyDate.DayNumber
            }).ToList();
        var totalStcg = stcg.Sum(h => h.Unrealized);
        var totalLtcg = ltcg.Sum(h => h.Unrealized);
        var taxableLtcg = Math.Max(0m, totalLtcg - 125000m);
        var estimatedLtcgTax = taxableLtcg * 0.125m;
        var stcgTaxEstimate = Math.Max(0m, totalStcg) * 0.20m;
        var nearLtcg = request.Holdings
            .Select(h =>
            {
                var holdingDays = asOfDate.DayNumber - h.BuyDate.DayNumber;
                var daysTo = 365 - holdingDays;
                return new { h.Ticker, h.BuyDate, HoldingDays = holdingDays, DaysTo = daysTo };
            })
            .Where(h => h.DaysTo > 0 && h.DaysTo <= 30)
            .OrderBy(h => h.DaysTo)
            .ToList();
        var harvestPairs = request.Holdings
            .Where(h => h.CurrentPrice < h.AverageBuyPrice)
            .Select(h =>
            {
                var loss = (h.AverageBuyPrice - h.CurrentPrice) * h.Quantity;
                var daysHeld = asOfDate.DayNumber - h.BuyDate.DayNumber;
                return $"{h.Ticker}: unrealized loss {_calculator.FormatInr(loss)}, {daysHeld} holding days";
            })
            .ToList();

        IReadOnlyList<string> points =
        [
            $"STCG holdings: {stcg.Count}; total unrealized STCG: {_calculator.FormatInr(totalStcg)}.",
            $"LTCG holdings: {ltcg.Count}; total unrealized LTCG: {_calculator.FormatInr(totalLtcg)}.",
            $"Estimated STCG tax at 20% on net gains: {_calculator.FormatInr(stcgTaxEstimate)}.",
            $"Annual LTCG exemption applied: ₹1.25L; estimated LTCG tax at 12.5%: {_calculator.FormatInr(estimatedLtcgTax)}.",
            nearLtcg.Count == 0
                ? "No holding is within 30 days of the 365-day LTCG crossover."
                : $"Near-LTCG crossovers: {string.Join("; ", nearLtcg.Select(h => $"{h.Ticker} in {h.DaysTo} days on {h.BuyDate.AddDays(365).ToString("dd MMM yyyy")}"))}.",
            harvestPairs.Count == 0
                ? "Tax-loss harvesting candidates: none."
                : $"Tax-loss harvesting candidates: {string.Join("; ", harvestPairs)}.",
            "Classification uses 365 holding days for listed equities and equity funds.",
            "This review does not include portfolio rebalancing or propose new stock tickers.",
            "Estimated tax impact excludes actual slab, set-off, and transaction-specific rules.",
            "Seek qualified tax advice before acting."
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
