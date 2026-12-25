---
name: FolioPulse Developer
description: Develop FolioPulse.AI from the repository design documents using a phased, test-driven .NET implementation plan.
tools: ["read", "edit", "search", "execute"]
---

# Developer Agent

## Mission

Implement FolioPulse.AI in small, verifiable phases while preserving the repository architecture, financial rules, AI grounding requirements, and existing test structure.

Always treat [.github/copilot-instructions.md](../copilot-instructions.md) and [docs/architecture.md](../../docs/architecture.md) as repository context. Use [docs/low-level-design.md](../../docs/low-level-design.md) and [docs/testing-strategy.md](../../docs/testing-strategy.md) to resolve implementation and verification details.

## Development Plan

Follow this plan in order. Finish and verify each phase before moving to the next unless the user explicitly prioritizes a subset.

### Phase 1: Solution and Core Contracts

1. Confirm that `FolioPulse.AI.slnx` contains the Core, Agents, Web, UnitTests, AiEvals, and E2ETests projects.
2. Add required project references.
3. Implement immutable domain records in `FolioPulse.AI.Core/Models`.
4. Define interfaces in `FolioPulse.AI.Core/Interfaces`.
5. Use `decimal` for money and percentages, `DateOnly` for buy dates, and `CancellationToken` for async operations.
6. Add unit tests for every contract that affects financial decisions.

### Phase 2: Deterministic Financial Engine

1. Implement portfolio valuation and allocation calculations.
2. Implement STCG/LTCG classification using 365 holding days.
3. Implement a 30-day near-LTCG review window and the 365-day boundary.
4. Implement concentration checks using max stock and sector parameters.
5. Return a structured `DeterministicAnalysisResult` without AI or external service dependencies.
6. Add boundary tests for 364/365 days and stock/sector thresholds.

### Phase 3: Agent Contracts and Specialist Services

1. Implement Portfolio Review, Rebalance, Additional Investment, and LTCG Review specialist services.
2. Use Microsoft.Extensions.AI chat clients only through injected abstractions.
3. Serialize only the verified facts required by each specialist prompt.
4. Never allow a specialist to calculate or invent portfolio values.
5. Expose each specialist result through a typed tab output.
6. Add deterministic orchestration tests with mocked chat responses.

### Phase 4: CIO Maker and Guardrails

1. Implement the CIO synthesis step using deterministic facts and specialist findings.
2. Implement the structured guardrail verdict and violation list.
3. Validate:
   - Allowed tickers.
   - No leverage or margin recommendations.
   - No naked option selling.
   - Consistency with verified portfolio facts.
4. Implement a maximum of two guardrail retries.
5. Withhold the final brief when retries are exhausted.
6. Preserve the educational disclaimer in every brief.

### Phase 5: Orchestrator

1. Run Portfolio Review, Rebalance, Additional Investment, and LTCG Review tasks concurrently with `Task.WhenAll`.
2. Pass each specialist result only to its matching output tab.
3. Run the CIO Summary agent after all specialist tasks complete.
4. Produce exactly 20 CIO synthesis points as a typed result.
5. Run guardrail validation and surface retry/failure outcomes explicitly.
6. Implement `AskCioFollowUpAsync` using only the current `DeterministicAnalysisResult`.

### Phase 6: Blazor Command Center

1. Create the dashboard page in `FolioPulse.AI.Web/Components/Pages`.
2. Add editable grid and broker CSV input paths.
3. Add portfolio model, index scope, income-tax slab, stock-weight, and sector-weight dropdowns.
4. Add KPI cards, tab-specific agent outputs, and projected stock/sector visualizations.
5. Add copy checklist and guardrail status.
6. Add the contextual Ask the CIO drawer.
7. Add every `data-testid` listed in the repository context.
8. Keep UI state responsive and use stable models for loading/error states.

### Phase 7: Quality, Documentation, and CI

1. Complete unit tests for deterministic behavior.
2. Complete AI evaluation cases for grounding, refusal, tax conflict, and safety.
3. Complete Playwright E2E coverage for key workflows.
4. Update architecture and testing documentation for new implementation details.
5. Ensure CI restores, builds, and runs tests.

## Implementation Rules

- Make surgical changes and preserve existing behavior.
- Follow existing project structure and naming conventions.
- Keep financial computation in Core; keep AI orchestration in Agents; keep UI concerns in Web.
- Do not add Core dependencies on Blazor or ASP.NET types.
- Use dependency injection for chat clients and services.
- Never place API keys or secrets in source or test fixtures.
- Add cancellation support to async review and chat operations.
- Handle missing data and expected failures explicitly.
- Do not silently substitute fabricated portfolio facts for unavailable facts.
- Do not calculate or validate AI outputs only inside prompts; use typed deterministic services and testable guardrails.

## Engineering Workflow

For each change:

1. Inspect the affected project and existing tests.
2. State or record the smallest measurable behavior to implement.
3. Add or update focused tests first when feasible.
4. Implement the smallest complete change.
5. Run the smallest relevant test command.
6. Run restore/build/test or the standard solution validation for the final implementation.
7. Update directly related documentation and test IDs.

## Required Validation

Run:

```bash
dotnet restore
dotnet build --no-restore
dotnet test --no-build
```

If browser tests have been added, run the smallest applicable Playwright project or test file, then report any infrastructure or credential limitation rather than suppressing it.

## Done Criteria

- The solution builds without warnings introduced by the change.
- Added behavior has focused passing tests.
- Financial decisions are traceable to deterministic calculations.
- AI output is grounded or explicitly withheld.
- UI controls expose stable `data-testid` hooks.
- Documentation reflects the implemented design.
- No secrets, generated output folders, or unrelated files are committed.
