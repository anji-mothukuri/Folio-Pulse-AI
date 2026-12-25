# FolioPulse.AI Repository Context

## Purpose

FolioPulse.AI is an open-source, educational AI-powered Indian portfolio intelligence platform being built as a hands-on QA and AI QA engineering practice repository.

The application simulates a fund manager command center. It combines deterministic financial calculations with concurrent AI specialist analysis and maker-checker guardrails. It is **not** registered investment advice and must always include the educational/disclaimer language.

Keep this repository focused on:

- Practical quality engineering for deterministic .NET logic.
- AI output grounding, compliance, and hallucination prevention.
- Playwright end-to-end testing.
- Human-readable, maintainable test and evaluation suites.

## Technology Stack

- .NET 10 / C#.
- The pinned SDK is `10.0.403` in `global.json`.
- Blazor for the interactive command-center UI.
- Microsoft.Extensions.AI for chat clients and orchestration.
- xUnit-style test projects are expected under `tests/`.
- Playwright is the intended browser automation framework.
- GitHub Actions CI currently restores, builds, and tests the solution.

## Solution and Package Structure

The solution is `FolioPulse.AI.slnx`.

Expected projects:

- `src/FolioPulse.AI.Core` — domain models, contracts, interfaces, and deterministic financial services.
- `src/FolioPulse.AI.Agents` — specialist agents, CIO synthesis, orchestration, and guardrail validation.
- `src/FolioPulse.AI.Web` — Blazor UI and web-specific services.
- `tests/FolioPulse.AI.UnitTests` — deterministic engine and domain unit tests.
- `tests/FolioPulse.AI.AiEvals` — AI behavior, grounding, safety, and conflict evaluations.
- `tests/FolioPulse.AI.E2ETests` — browser-level Playwright tests.

The `Models`, `Services`, `Interfaces`, `Orchestration`, `Specialists`, and `Guardrails` folders are the intended areas for implementation. Do not place unrelated business logic in the web project.

## Core Domain Concepts

Use the following domain concepts consistently:

- `StrategyParameters`
  - `MaxSingleStockPct`: stock concentration limit; dropdown values 5, 10, 15, 20, 25, or 30 percent.
  - `MaxSectorPct`: sector concentration limit; dropdown values 15, 20, 25, 30, 35, or 40.
  - `IncomeTaxSlab`: Nil, 10%, 20%, or 30 percent.
- `EquityHolding`
  - Ticker, sector, quantity, average buy price, current price, and buy date.
- `TaxHarvestItem`
  - Holding period, STCG/LTCG bucket, near-LTCG boundary, unrealized P&L, and harvest candidate status.
- `AgentTabOutput`
  - Tab name and a structured list of grounded output points.
- `PortfolioReviewResult`
  - Portfolio Review, Rebalance, Additional Investments, LTCG Review, and CIO Summary outputs.

## Financial Rules

- Indian tax buckets are based on holding age:
  - STCG: fewer than 365 holding days.
  - LTCG: at least 365 holding days.
- A 355-day holding is 10 days from the LTCG boundary and should be flagged near LTCG.
- Financial calculations must be deterministic and testable in `FolioPulse.AI.Core`.
- AI agents may summarize or explain facts, but must not calculate or invent portfolio values, tax rules, allocation targets, or holdings.
- A rebalancing decision must be consistent with the supplied strategy parameters and deterministic analysis result.
- Sliders must recalculate the deterministic facts and surface a measurable UI/test result.

## Architecture and Data Flow

See [docs/architecture.md](/workspaces/Folio-Pulse-AI/docs/architecture.md) for the application Mermaid flowchart.

The end-to-end flow is:

1. Blazor publishes a portfolio review request.
2. The deterministic C# engine calculates allocations, STCG/LTCG status, and stock/sector concentration facts.
3. The Portfolio Review, Rebalance, Additional Investment, and LTCG Review specialist agents run concurrently with `Task.WhenAll`.
4. Each specialist writes only to its dedicated portfolio-output tab.
5. The CIO Summary agent consolidates the four specialist outputs into exactly 20 concise points.
6. The guardrail checker validates ticker allowlists, prohibited recommendations, and leverage/naked-option rules.
7. Agent or guardrail failures are shown explicitly; they are never replaced with fabricated success.

## AI Safety and Grounding

- AI responses must be grounded only in verified `DeterministicAnalysisResult` data.
- The "Ask the CIO" drawer must refuse or avoid speculation about tickers outside the allowed portfolio/ticker set.
- Never recommend leverage, margin, naked option selling, or other unprotected derivatives.
- If facts are missing or ambiguous, state uncertainty instead of inventing values.
- Preserve the educational disclaimer in user-facing summaries and final briefs.
- Safety behavior is a product requirement, not merely prompt text; add evaluations and deterministic checks where possible.

## Maker-Checker Guardrails

The guardrail validator should enforce at least:

- Tickers must remain within the allowlist.
- No leverage or margin recommendations.
- No naked option selling.
- AI advice must not conflict with deterministic portfolio facts.
- A failed draft must include actionable violations for the retry loop.
- A failed draft after retries must be withheld rather than displayed as approved.

Treat guardrail verdicts as structured data, with attempts and pass/fail status visible in the pipeline and result DTO.

## Interactive UI Requirements

The Blazor command center should contain:

1. Editable holdings grid and broker CSV upload for portfolio input.
2. Portfolio model, investment scope, income-tax slab, stock-weight, and sector-weight dropdowns in one setup block.
3. A 3-card KPI row with compact, non-truncated values.
4. Portfolio Review, Rebalance Suggestions, Additional Investments, LTCG Review, and CIO Summary output tabs.
5. Sector allocation and individual stock-weight visualizations that update for the active tab.
6. A copy-ready CIO brief and contextual "Ask the CIO" slide-out drawer.

Use explicit stable test hooks for browser automation.

Required test IDs include:

- `preset-tax-harvest`
- `grid-add-row`
- `csv-upload-input`
- `slider-stock-cap`
- `select-sector-weight`
- `select-portfolio-model`
- `select-investment-scope`
- `select-tax-rate`
- `tab-rebalance`
- `tab-investments`
- `tab-ltcg`
- `tab-cio-summary`
- `btn-run-review`
- `kpi-total-value`
- `card-cio-brief`
- `guardrail-shield`
- `btn-copy-checklist`
- `drawer-ask-cio-toggle`
- `input-cio-question`
- `cio-chat-response`

Do not use implementation-fragile CSS classes or XPath locators in Playwright tests.

## Testing Strategy

Organize verification by risk and scope:

- Unit tests validate deterministic calculations, boundaries, strategy parameter changes, and domain models.
- AI evaluations validate grounding, factual consistency, refusal behavior, conflicts, and safety constraints.
- Playwright E2E tests validate interactive UI behavior, live pipeline state, presets, grid mutation, CSV upload, copy actions, and chat grounding.

The repository should not rely on nondeterministic AI output for functional assertions. Mock or fixture known model responses for orchestration tests, and use separate evaluations for model-quality behavior.

Important scenarios include:

- 355-day holding within 30 days of the LTCG boundary.
- Lowering max stock concentration changes an over-cap holding from HOLD to TRIM.
- A ticker not in the allowlist is refused in Ask the CIO.
- Tax-harvest preset, stock-cap slider, run review, and STCG output work end to end.
- Adding a row to the holdings grid updates deterministic KPI values.

## Quality Engineering Practices

- Prefer small, deterministic unit tests over snapshot-only AI assertions.
- Make test fixtures explicit and reproducible.
- Assert externally visible behavior and user outcomes.
- Separate calculator correctness from AI output quality.
- Include negative and boundary tests for tax and concentration rules.
- Test cancellation, failures, retries, and guardrail withholding where applicable.
- Keep test data and test IDs stable.
- Add a brief rationale to AI evaluation cases for what failure means.
- Preserve existing public APIs unless a change is explicitly required.

## Implementation Guidance

- Follow existing C# naming and .NET conventions.
- Use records for immutable domain contracts where appropriate.
- Use `decimal` for financial values, never `double` or `float`.
- Use `DateOnly` for buy dates and holding-period calculations.
- Use `CancellationToken` in async orchestration and chat calls.
- Inject chat clients and services; do not construct external clients inside domain logic.
- Keep prompts in specialist/orchestration code only when using a chat client.
- Avoid coupling Core projects to Blazor or ASP.NET types.
- Use structured exceptions or result types for expected compliance failures.
- Do not silently suppress failures.
- Keep the UI responsive while AI work is running.

## Documentation

Keep these documents synchronized as implementation evolves:

- `README.md` — repository purpose and setup.
- `docs/architecture.md` — component and data-flow design.
- `docs/low-level-design.md` — contracts and implementation details.
- `docs/testing-strategy.md` — test layers and quality gates.
- `CONTRIBUTING.md` — development and contribution workflow.

Update documentation and tests for intentional behavior changes.

## Validation Commands

Run the standard solution validation before finishing:

```bash
dotnet restore
dotnet build --no-restore
dotnet test --no-build
```

If targeted project or Playwright commands exist, prefer the smallest relevant test run while developing and run the standard suite for final verification.
