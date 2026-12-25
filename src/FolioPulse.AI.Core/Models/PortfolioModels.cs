namespace FolioPulse.AI.Core.Models;

public sealed record PortfolioHolding(
    string Ticker,
    string Sector,
    int Quantity,
    decimal AverageBuyPrice,
    decimal CurrentPrice,
    DateOnly BuyDate);

public sealed record PortfolioReviewRequest(
    IReadOnlyList<PortfolioHolding> Holdings,
    decimal MaxStockWeightPct,
    decimal MaxSectorWeightPct,
    string PortfolioModel,
    string InvestmentScope,
    string IncomeTaxSlab);

public sealed record AgentTabOutput(
    string TabName,
    IReadOnlyList<string> Points);

public sealed record PortfolioReviewResult(
    AgentTabOutput PortfolioReview,
    AgentTabOutput Rebalance,
    AgentTabOutput AdditionalInvestments,
    AgentTabOutput LtcgReview,
    AgentTabOutput CioSummary);
