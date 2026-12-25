# Low-Level Design

# Low-Level Design

## Projects

- `FolioPulse.AI.Core` contains immutable portfolio contracts and agent interfaces.
- `FolioPulse.AI.Agents` contains the specialist agents, CIO synthesis agent, and parallel orchestrator.
- `FolioPulse.AI.Web` contains the Blazor UI and dependency-injection wiring.

## Core Contracts

```text
PortfolioHolding
PortfolioReviewRequest
AgentTabOutput
PortfolioReviewResult
IPortfolioTabAgent
ICioSummaryAgent
IPortfolioReviewOrchestrator
```

`PortfolioReviewRequest` carries holdings, `MaxStockWeightPct`, `MaxSectorWeightPct`, `PortfolioModel`, `InvestmentScope`, and `IncomeTaxSlab`.

`PortfolioReviewResult` contains:

- `PortfolioReview`
- `Rebalance`
- `AdditionalInvestments`
- `LtcgReview`
- `CioSummary`

## Agent Responsibilities

| Agent | Tab | Output |
|---|---|---|
| PortfolioReviewAgent | Portfolio review | 10-point verified portfolio summary |
| RebalanceAgent | Rebalance suggestions | 10-point concentration and rebalance findings |
| AdditionalInvestmentAgent | Additional investments | 10-point findings constrained to the selected index scope |
| LtcgReviewAgent | LTCG review | 10-point STCG/LTCG and boundary findings |
| CioSummaryAgent | CIO summary | 20-point synthesis of specialist outputs |

## Orchestration

`PortfolioReviewOrchestrator` creates four specialist tasks and awaits them with `Task.WhenAll`. After completion, it invokes `CioSummaryAgent`. No specialist and no CIO agent calculates values; they consume verified request data and provide grounded recommendations.

## Guardrails

The UI and later guardrail validation must:

- Allow only portfolio/index tickers for recommendations.
- Reject leverage, margin, and naked derivative recommendations.
- Reconcile recommendations with stock/sector concentration facts.
- Preserve educational/disclaimer language.
- Surface the exact failed agent and an explicit retry/error state.
