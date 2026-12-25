# Architecture

FolioPulse.AI uses a Blazor command center to collect portfolio and strategy inputs, a deterministic C# financial engine to calculate verified facts, concurrent AI specialists to interpret those facts, and a maker-checker loop to enforce guardrails before producing a brief.

## Application and Data Flow

```mermaid
flowchart TD
    U[Investor / QA User] --> UI[Blazor Command Center]

    subgraph INPUTS["Portfolio Inputs"]
        PRESET[1-Click Presets]
        GRID[Editable Holdings Grid]
        CSV[Broker CSV Upload]
        SLIDER[What-If Strategy Sliders]
    end

    UI --> PRESET
    UI --> GRID
    UI --> CSV
    UI --> SLIDER

    PRESET --> CTX[Portfolio and Strategy Context]
    GRID --> CTX
    CSV --> CTX
    SLIDER --> CTX

    CTX --> ENGINE[Deterministic C# Financial Engine]
    ENGINE --> FACTS[Deterministic Analysis Result]

    FACTS --> ORCH[Fund Manager Orchestrator]
    SLIDER --> ORCH

    ORCH -->|Task.WhenAll| RB[Rebalance Specialist]
    ORCH -->|Task.WhenAll| TAX[Indian Tax Specialist]
    ORCH -->|Task.WhenAll| HEDGE[Derivatives/Hedge Specialist]

    RB --> FINDINGS[Aggregated Desk Findings]
    TAX --> FINDINGS
    HEDGE --> FINDINGS

    FINDINGS --> CIO[CIO Maker]
    FACTS --> CIO
    SLIDER --> CIO
    CIO --> DRAFT[Draft Executive Brief]

    DRAFT --> CHECK[Guardrail Checker]
    FACTS --> CHECK
    CHECK -->|Approved| RESULT[Approved Daily Fund Brief]
    CHECK -->|Violations and retries remaining| RETRY[Retry with Feedback]
    RETRY --> CIO
    CHECK -->|Retry limit exceeded| WITHHELD[Brief Withheld]

    RESULT --> DASH[Executive Dashboard]
    WITHHELD --> DASH
    DASH --> KPIs[KPI Strip]
    DASH --> CHART[Sector Concentration Chart]
    DASH --> CARDS[Desk Findings and Checklist]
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
| Blazor Command Center | Collects presets, holdings, CSV data, and what-if parameters; reports live pipeline status. |
| Deterministic C# Engine | Calculates allocations, STCG/LTCG status, concentration, and protective-put facts. |
| Specialist Agents | Interpret only facts supplied for rebalance, tax, and hedge analysis. |
| CIO Maker | Synthesizes specialist findings into an executive brief. |
| Guardrail Checker | Validates allowlisted tickers, prohibited leverage, naked options, and factual consistency. |
| Ask the CIO | Answers follow-up questions strictly from the current verified portfolio snapshot. |
| Test Suites | Verify deterministic calculations, AI grounding/safety, and interactive browser behavior. |

## Live Pipeline States

The UI receives `IProgress<PipelineProgress>` updates and displays:

```text
Idle -> Running -> Completed
                    |
                    +-> Retrying -> Completed
                    |
                    +-> Failed
```

The status pipeline covers the math engine, rebalance agent, tax agent, hedge agent, and CIO/guardrail stage. A specialist failure should be shown explicitly rather than replaced with an inferred successful result.
