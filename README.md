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

For a plain-text explanation of the solution structure and request-to-tab data
flow, see [docs/code-and-data-flow.txt](./docs/code-and-data-flow.txt).

## AI model configuration

Microsoft.Extensions.AI is integrated in the Agents project. AI generation is
disabled by default, so the application runs with deterministic fallback output.

Set `AI:Enabled=true` and `OPENAI_API_KEY` to enable model-generated tab prose.
Set `AI:Model` to the provider model name. Do not commit API keys.

The app listens on port `5058`. In Codespaces or a dev container, open the **Ports**
tab in VS Code, set port `5058` to **Public** or **Private**, and open its forwarded
address. You can also verify the local endpoint from the terminal:

```bash
curl -I http://localhost:5058/
```

