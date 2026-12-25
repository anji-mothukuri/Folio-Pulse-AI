# Folio-Pulse-AI
Open-source AI-powered portfolio intelligence platform

cd /workspaces/Folio-Pulse-AI
dotnet restore
dotnet run --project src/FolioPulse.AI.Web --launch-profile http

The app listens on port `5058`. In Codespaces or a dev container, open the **Ports**
tab in VS Code, set port `5058` to **Public** or **Private**, and open its forwarded
address. You can also verify the local endpoint from the terminal:

```bash
curl -I http://localhost:5058/
```

