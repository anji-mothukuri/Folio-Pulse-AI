using FolioPulse.AI.Agents.Orchestration;
using FolioPulse.AI.Agents.Specialists;
using FolioPulse.AI.Agents.Services;
using FolioPulse.AI.Core.Models;
using FolioPulse.AI.Core.Services;
using FolioPulse.AI.Core.Interfaces;
using Xunit;

namespace FolioPulse.AI.UnitTests;

public sealed class PortfolioAgentTests
{
    [Fact]
    public void DefaultTargetAllocationUsesLargeMidSmallDebtAndGoldSplit()
    {
        var targets = new TargetAllocation();

        Assert.Equal(50m, targets.LargeCapPct);
        Assert.Equal(30m, targets.MidAndSmallCapPct);
        Assert.Equal(20m, targets.DebtAndGoldPct);
        Assert.Equal(100m,
            targets.LargeCapPct +
            targets.MidAndSmallCapPct +
            targets.DebtAndGoldPct);
    }

    [Fact]
    public void AgentScopePromptsLoadSeparateResponsibilities()
    {
        Assert.Contains("The top three concentration risks", AgentScopePrompts.Load("portfolio-review"));
        Assert.Contains("Net-zero", AgentScopePrompts.Load("rebalance"));
        Assert.Contains("No cash available to deploy", AgentScopePrompts.Load("additional-investments"));
        Assert.Contains("₹1.25 lakh", AgentScopePrompts.Load("tax-review"));
        Assert.Contains("exactly 20", AgentScopePrompts.Load("cio-summary"));
    }
    [Fact]
    public void BrokerCsvParserIgnoresUnexpectedExtraColumn()
    {
        var csv = """
ticker,sector,quantity,avgPrice,currentPrice,buyDate
TCS,IT,25,3920.00,3780.40,94510.00,2025-05-20
""";

        var parsed = BrokerCsvParser.TryParse(csv, out var holdings, out var error);

        Assert.True(parsed, error);
        var holding = Assert.Single(holdings);
        Assert.Equal("TCS", holding.Ticker);
        Assert.Equal(25, holding.Quantity);
        Assert.Equal(new DateOnly(2025, 5, 20), holding.BuyDate);
    }

    [Fact]
    public void BrokerCsvParserLoadsTest2Csv()
    {
        var csvPath = Path.GetFullPath(
            "../../../../TestData/test2.csv",
            AppContext.BaseDirectory);

        var parsed = BrokerCsvParser.TryParse(
            File.ReadAllText(csvPath),
            out var holdings,
            out var error);

        Assert.True(parsed, error);
        Assert.Equal(8, holdings.Count);
        Assert.Contains(holdings, h => h.Ticker == "TCS");
    }

    [Fact]
    public async Task PlainTextCioChatExtractsExplicitHoldingAndRunsVerificationInput()
    {
        var chat = new DeterministicPortfolioChatService();

        var result = await chat.ProcessAsync(
            "RELIANCE,Energy,40,2580,2475,2025-01-01",
            [],
            15m,
            25m,
            "Equity heavy",
            "Nifty 100",
            "Nil tax slab");

        Assert.Equal("RELIANCE", Assert.Single(result.Holdings!).Ticker);
        Assert.Equal(40, result.Holdings!.Single().Quantity);
        Assert.Equal(2475m, result.Holdings!.Single().CurrentPrice);
    }

    [Fact]
    public async Task ParallelOrchestratorReturnsDedicatedAndCioOutputs()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var request = CreateRequest(today);
        var orchestrator = new PortfolioReviewOrchestrator();

        var result = await orchestrator.RunAsync(request);

        Assert.Equal("PortfolioReview", result.PortfolioReview.TabName);
        Assert.Equal("Rebalance", result.Rebalance.TabName);
        Assert.Equal("AdditionalInvestments", result.AdditionalInvestments.TabName);
        Assert.Equal("LtcgReview", result.LtcgReview.TabName);
        Assert.Equal("CioSummary", result.CioSummary.TabName);
        Assert.Equal(20, result.CioSummary.Points.Count);
    }

    [Fact]
    public async Task LtcgAgentFlagsHoldingWithinThirtyDays()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var request = CreateRequest(today.AddDays(-355));
        var agent = new LtcgReviewAgent();

        var result = await agent.AnalyzeAsync(request);

        Assert.Contains(result.Points, point => point.Contains("Near-LTCG crossovers:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RebalanceAgentCountsHoldingOverStockLimit()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var request = CreateRequest(today, maxStockWeightPct: 30m);
        var agent = new RebalanceAgent();

        var result = await agent.AnalyzeAsync(request);

        Assert.Contains(result.Points, point => point.StartsWith("Existing-capital drift analysis only;", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AdditionalInvestmentAgentReturnsNoCashStateWhenCashIsZero()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var request = CreateRequest(today);
        var agent = new AdditionalInvestmentAgent();

        var result = await agent.AnalyzeAsync(request);

        Assert.Contains("No cash available to deploy.", result.Points);
        Assert.Contains("No additional-investment allocation is proposed.", result.Points);
    }

    [Fact]
    public async Task RebalanceAgentReturnsNetZeroExistingCapitalBalance()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var request = CreateRequest(today);
        var agent = new RebalanceAgent();

        var result = await agent.AnalyzeAsync(request);

        Assert.Contains(result.Points, point => point.StartsWith("Net-zero balance:", StringComparison.Ordinal));
    }

    [Fact]
    public void CoreCalculatorUses365DayTaxBoundary()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var request = new PortfolioReviewRequest(
            [
                new PortfolioHolding("A", "Technology", 1, 100m, 100m, today.AddDays(-364)),
                new PortfolioHolding("B", "Financial", 1, 100m, 100m, today.AddDays(-365))
            ],
            15m,
            25m,
            "Hybrid",
            "Nifty 250",
            "20% tax slab");
        var calculator = new PortfolioCalculator();

        var result = calculator.Analyze(request, today);

        Assert.Equal("STCG", result.Holdings[0].TaxBucket);
        Assert.Equal("LTCG", result.Holdings[1].TaxBucket);
        Assert.Equal(1, result.NearLtcgCount);
    }

    [Fact]
    public async Task SpecialistUsesInjectedChatServiceForTabOutput()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var request = CreateRequest(today);
        var agent = new RebalanceAgent(
            new PortfolioCalculator(),
            new MockAgentChatService());

        var result = await agent.AnalyzeAsync(request);

        Assert.Equal("Rebalance", result.TabName);
        Assert.Equal(10, result.Points.Count);
        Assert.Contains("Mocked model finding", result.Points[0]);
    }

    [Fact]
    public async Task SpecialistAcceptsFewerThanTenModelPoints()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var request = CreateRequest(today);
        var agent = new RebalanceAgent(
            new PortfolioCalculator(),
            new ShortMockAgentChatService());

        var result = await agent.AnalyzeAsync(request);

        Assert.Equal("Rebalance", result.TabName);
        Assert.Equal(6, result.Points.Count);
    }

    private static PortfolioReviewRequest CreateRequest(
        DateOnly buyDate,
        decimal maxStockWeightPct = 15m)
    {
        return new PortfolioReviewRequest(
            [
                new PortfolioHolding("HDFCBANK", "Financial", 75, 1580m, 1662m, buyDate),
                new PortfolioHolding("TCS", "Technology", 30, 3900m, 3820m,
                    buyDate.AddDays(-300))
            ],
            maxStockWeightPct,
            25m,
            "Equity heavy",
            "Nifty 100",
            "Nil tax slab");
    }
}

public sealed class MockAgentChatService : IAgentChatService
{
    public bool IsConfigured => true;

    public Task<IReadOnlyList<string>> GeneratePointsAsync(
        string agentName,
        string roleInstruction,
        string verifiedFactsJson,
        int expectedPointCount,
        IReadOnlyList<string> deterministicFallback,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var points = Enumerable.Range(1, expectedPointCount)
            .Select(index =>
                index == 1
                    ? $"Mocked model finding for {agentName}"
                    : $"Mocked grounded point {index}")
            .ToList();
        return Task.FromResult<IReadOnlyList<string>>(points);
    }
}

public sealed class ShortMockAgentChatService : IAgentChatService
{
    public bool IsConfigured => true;

    public Task<IReadOnlyList<string>> GeneratePointsAsync(
        string agentName,
        string roleInstruction,
        string verifiedFactsJson,
        int maxPointCount,
        IReadOnlyList<string> deterministicFallback,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<string>>(
            ["Dynamic point 1", "Dynamic point 2", "Dynamic point 3",
             "Dynamic point 4", "Dynamic point 5", "Dynamic point 6"]);
    }
}
