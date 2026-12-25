using FolioPulse.AI.Agents.Orchestration;
using FolioPulse.AI.Agents.Specialists;
using FolioPulse.AI.Core.Models;
using FolioPulse.AI.Core.Services;
using FolioPulse.AI.Core.Interfaces;
using Xunit;

namespace FolioPulse.AI.UnitTests;

public sealed class PortfolioAgentTests
{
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

        Assert.Contains("1 holding(s) are within 30 days", result.Points[2]);
    }

    [Fact]
    public async Task RebalanceAgentCountsHoldingOverStockLimit()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var request = CreateRequest(today, maxStockWeightPct: 30m);
        var agent = new RebalanceAgent();

        var result = await agent.AnalyzeAsync(request);

        Assert.Contains("2 holding(s)", result.Points[0]);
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
