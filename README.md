# Folio-Pulse-AI
Open-source AI-powered portfolio intelligence platform

cd /workspaces/Folio-Pulse-AI
dotnet restore
dotnet run --project src/FolioPulse.AI.Web --launch-profile http

## Architecture

The solution uses a Blazor command center, a deterministic Core project, and an Agents project.
After submission, four specialist agents run concurrently:

- Portfolio Review
- Rebalance Suggestions
- Additional Investments
- LTCG Review

Each specialist publishes output for its dedicated tab. A CIO Summary agent then consolidates
all specialist findings into exactly 20 points.

The application uses typed `PortfolioReviewRequest` and `PortfolioReviewResult` contracts.

The app listens on port `5058`. In Codespaces or a dev container, open the **Ports**
tab in VS Code, set port `5058` to **Public** or **Private**, and open its forwarded
address. You can also verify the local endpoint from the terminal:

```bash
curl -I http://localhost:5058/
```

