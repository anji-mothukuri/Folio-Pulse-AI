using FolioPulse.AI.Core.Models;

namespace FolioPulse.AI.Core.Interfaces;

public interface IPortfolioTabAgent
{
    string TabName { get; }
    Task<AgentTabOutput> AnalyzeAsync(
        PortfolioReviewRequest request,
        CancellationToken cancellationToken = default);
}

public interface ICioSummaryAgent
{
    Task<AgentTabOutput> ConsolidateAsync(
        PortfolioReviewRequest request,
        IReadOnlyList<AgentTabOutput> specialistOutputs,
        CancellationToken cancellationToken = default);
}

public interface IPortfolioReviewOrchestrator
{
    Task<PortfolioReviewResult> RunAsync(
        PortfolioReviewRequest request,
        CancellationToken cancellationToken = default);
}

public interface IPortfolioCalculator
{
    DeterministicAnalysisResult Analyze(
        PortfolioReviewRequest request,
        DateOnly? asOfDate = null);

    string FormatInr(decimal value);
}

public interface IAgentChatService
{
    bool IsConfigured { get; }

    Task<IReadOnlyList<string>> GeneratePointsAsync(
        string agentName,
        string roleInstruction,
        string verifiedFactsJson,
        int maxPointCount,
        IReadOnlyList<string> deterministicFallback,
        CancellationToken cancellationToken = default);
}

public sealed record CioChatResult(
    string Response,
    IReadOnlyList<PortfolioHolding>? Holdings = null);

public interface IPortfolioChatService
{
    Task<CioChatResult> ProcessAsync(
        string question,
        IReadOnlyList<PortfolioHolding> currentHoldings,
        decimal stockCapPct,
        decimal sectorCapPct,
        string portfolioModel,
        string investmentScope,
        string incomeTaxSlab,
        CancellationToken cancellationToken = default);
}
