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
    string IncomeTaxSlab,
    decimal AvailableCashForDeployment = 0m,
    TargetAllocation? TargetAllocation = null);

public sealed record TargetAllocation(
    decimal LargeCapPct = 60m,
    decimal MidCapPct = 20m,
    decimal SmallCapPct = 10m,
    decimal DebtAndGoldPct = 10m);

public sealed record AgentTabOutput(
    string TabName,
    IReadOnlyList<string> Points);

public sealed record PortfolioReviewResult(
    AgentTabOutput PortfolioReview,
    AgentTabOutput Rebalance,
    AgentTabOutput AdditionalInvestments,
    AgentTabOutput LtcgReview,
    AgentTabOutput CioSummary);

public sealed record HoldingAnalysis(
    string Ticker,
    string Sector,
    decimal MarketValue,
    decimal WeightPct,
    int HoldingDays,
    string TaxBucket,
    int DaysToLtcg,
    bool IsNearLtcg);

public sealed record SectorAnalysis(
    string Sector,
    decimal MarketValue,
    decimal WeightPct,
    bool IsOverLimit);

public sealed record StockConcentrationAnalysis(
    string Ticker,
    decimal WeightPct,
    bool IsOverLimit,
    string Recommendation);

public sealed record DeterministicAnalysisResult(
    decimal TotalMarketValue,
    decimal HarvestableLoss,
    HoldingAnalysis LargestPosition,
    IReadOnlyList<HoldingAnalysis> Holdings,
    IReadOnlyList<SectorAnalysis> Sectors,
    IReadOnlyList<StockConcentrationAnalysis> StockConcentration,
    int StcgCount,
    int LtcgCount,
    int NearLtcgCount);
