# Architecture

FolioPulse.AI uses a Blazor command center to collect portfolio and strategy inputs, a deterministic C# financial engine to calculate verified facts, four concurrent specialist agents for dedicated output tabs, and a CIO synthesis agent that consolidates all findings.

## Application and Data Flow

```mermaid
flowchart TD
    U[Investor / QA User] --> UI[Blazor Command Center]

    subgraph INPUTS["Portfolio Inputs"]
        PRESET[1-Click Presets]
        GRID[Editable Holdings Grid]
        CSV[Broker CSV Upload]
        STRATEGY[Stock/Sector Weight Dropdowns]
    end

    UI --> PRESET
    UI --> GRID
    UI --> CSV
    UI --> STRATEGY

    PRESET --> CTX[Portfolio and Strategy Context]
    GRID --> CTX
    CSV --> CTX
    STRATEGY --> CTX

    CTX --> ENGINE[Deterministic C# Financial Engine]
    ENGINE --> FACTS[Deterministic Analysis Result]

    FACTS --> ORCH[Fund Manager Orchestrator]
    STRATEGY --> ORCH

    ORCH -->|Task.WhenAll| REVIEW[Portfolio Review Agent]
    ORCH -->|Task.WhenAll| RB[Rebalance Agent]
    ORCH -->|Task.WhenAll| INVEST[Additional Investment Agent]
    ORCH -->|Task.WhenAll| LTCG[LTCG Review Agent]

    REVIEW --> REVIEWTAB[Portfolio Review Tab]
    RB --> RBTAB[Rebalance Suggestions Tab]
    INVEST --> INVESTTAB[Additional Investments Tab]
    LTCG --> LTCGTAB[LTCG Review Tab]

    REVIEWTAB --> CIO[CIO Summary Agent]
    RBTAB --> CIO
    INVESTTAB --> CIO
    LTCGTAB --> CIO
    FACTS --> CIO
    CIO --> CIOTAB[CIO Summary Tab]

    REVIEWTAB --> DASH[Executive Dashboard]
    RBTAB --> DASH
    INVESTTAB --> DASH
    LTCGTAB --> DASH
    CIOTAB --> DASH
    DASH --> KPIS[KPI Strip]
    DASH --> CHART[Projected Sector Allocation Graph]
    DASH --> STOCKS[Projected Individual Stock Weight Graph]
    DASH --> QAIO[Ask the CIO Drawer]

    FACTS --> QAIO
    QAIO --> GROUNDED[Grounded Follow-Up Response]
    GROUNDED --> QAIO
    DASH --> TEST[Test Hooks and Playwright/E2E]

    subgraph QUALITY["QA and AI Quality Gates"]
        UNIT[Core Unit Tests]
        AI[AI Evaluation Suite]
        E2E[Playwright E2E Tests]
    end

    ENGINE --> UNIT
    CIO --> AI
    CHECK --> AI
    TEST --> E2E
```

## Component Responsibilities

| Component | Responsibility |
|---|---|
| Blazor Command Center | Collects holdings/CSV data and portfolio model, index scope, tax slab, stock cap, and sector cap inputs. |
| Deterministic C# Engine | Calculates allocations, STCG/LTCG status, and stock/sector concentration facts. |
| Portfolio Review Agent | Produces the Portfolio Review tab output. |
| Rebalance Agent | Produces rebalance suggestions and concentration findings. |
| Additional Investment Agent | Produces suggestions constrained to the selected index scope. |
| LTCG Review Agent | Produces STCG/LTCG classification and 365-day boundary findings. |
| CIO Summary Agent | Consolidates all four specialist outputs into exactly 20 concise points. |
| Guardrail Checker | Validates allowlisted tickers, prohibited leverage, naked options, and factual consistency. |
| Ask the CIO | Answers follow-up questions strictly from the current verified portfolio snapshot. |
| Test Suites | Verify deterministic calculations, AI grounding/safety, and interactive browser behavior. |

## Agent Execution

After a portfolio review is submitted, `IPortfolioReviewOrchestrator` invokes the Portfolio Review, Rebalance, Additional Investment, and LTCG Review agents concurrently with `Task.WhenAll`. Each agent receives the same typed `PortfolioReviewRequest` and returns a typed `AgentTabOutput`.

When the specialist tasks complete, the CIO Summary agent receives all specialist outputs and produces a 20-point synthesis. The result is exposed to the UI as `PortfolioReviewResult`; tab navigation reads only the matching agent output.

An agent failure must be represented as an explicit tab error state. It must not be replaced by fabricated successful findings.
