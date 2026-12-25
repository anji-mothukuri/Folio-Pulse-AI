# Testing Strategy

# Testing Strategy

## Unit Tests

Add deterministic tests for:

- 364/365-day STCG/LTCG boundaries.
- Stock and sector concentration thresholds.
- Max stock dropdown values: 5, 10, 15, 20, 25, and 30 percent.
- Max sector dropdown values: 15, 20, 25, 30, 35, and 40.
- Tax-slab and investment-scope propagation.
- CSV parsing and invalid-row handling.

## Agent Tests

Test each specialist independently and the orchestrator as a concurrent workflow:

- Portfolio Review agent produces a 10-point result.
- Rebalance agent identifies stock weights above the request cap.
- Additional Investment agent remains within the selected investment scope.
- LTCG agent applies the 365-day rule and 30-day review window.
- CIO agent produces exactly 20 consolidated points.
- `Task.WhenAll` runs all four specialist tasks concurrently.
- Cancellation propagates to every agent.
- One specialist failure produces an explicit failure state, not a fallback success.

## AI Evaluations

Evaluate grounded and refusal behavior:

- Each tab output agrees with the typed deterministic facts.
- Additional-investment output does not invent holdings outside the selected scope.
- LTCG prose does not contradict holding dates or the 365-day rule.
- CIO summary does not conflict with specialist findings.
- No leverage, margin, or naked-option recommendation appears.
- Missing facts cause uncertainty rather than invented values.

## Playwright E2E

Primary stable test hooks:

- `select-portfolio-model`
- `select-investment-scope`
- `select-tax-rate`
- `slider-stock-cap`
- `select-sector-weight`
- `grid-add-row`
- `csv-upload-input`
- `btn-run-review`
- `tab-rebalance`
- `tab-investments`
- `tab-ltcg`
- `tab-cio-summary`
- `kpi-total-value`
- `card-cio-brief`
- `drawer-ask-cio-toggle`
- `input-cio-question`
- `cio-chat-response`

Functional assertions must verify that each tab displays only the corresponding agent output and that CIO summary has exactly 20 visible bullets.
