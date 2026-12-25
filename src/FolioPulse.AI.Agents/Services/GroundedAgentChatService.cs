using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;
using FolioPulse.AI.Core.Interfaces;
using FolioPulse.AI.Core.Models;

namespace FolioPulse.AI.Agents.Services;

public sealed class GroundedAgentChatService : IAgentChatService
{
    private readonly IChatClient _chatClient;

    public GroundedAgentChatService(IChatClient chatClient)
    {
        _chatClient = chatClient ?? throw new ArgumentNullException(nameof(chatClient));
    }

    public bool IsConfigured => true;

    public async Task<IReadOnlyList<string>> GeneratePointsAsync(
        string agentName,
        string roleInstruction,
        string verifiedFactsJson,
        int maxPointCount,
        IReadOnlyList<string> deterministicFallback,
        CancellationToken cancellationToken = default)
    {
        var prompt = new StringBuilder()
            .AppendLine($"You are the {agentName}.")
            .AppendLine(roleInstruction)
            .AppendLine("Use only these verified facts. Do not calculate or invent portfolio values.")
            .AppendLine("Do not invent tickers, prices, tax rules, sectors, target allocations, or investment recommendations.")
            .AppendLine("Use educational language and never present a guaranteed return.")
            .AppendLine(maxPointCount == 20
                ? "Return exactly 20 concise numbered or bulleted points."
                : $"Return at most {maxPointCount} concise bullet points.")
            .AppendLine("Return one point per line with no numbering, no headings, and no extra text.")
            .AppendLine("Verified facts:")
            .AppendLine(verifiedFactsJson)
            .ToString();

        try
        {
            var response = await _chatClient.GetResponseAsync(
                prompt,
                cancellationToken: cancellationToken);
            var points = ParsePoints(response.Text, maxPointCount);
            if (points.Count > 0 &&
                (maxPointCount != 20 || points.Count == 20))
                return points;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // A model/provider failure must not change portfolio facts or block deterministic fallback.
        }

        return deterministicFallback;
    }

    private static IReadOnlyList<string> ParsePoints(string? text, int maxCount)
    {
        if (string.IsNullOrWhiteSpace(text))
            return [];

        var points = text
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line =>
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("- ", StringComparison.Ordinal))
                    trimmed = trimmed[2..].Trim();
                else if (trimmed.StartsWith("* ", StringComparison.Ordinal))
                    trimmed = trimmed[2..].Trim();
                else if (trimmed.Length > 2 && char.IsDigit(trimmed[0]) &&
                         trimmed[1] is '.' or ')')
                    trimmed = trimmed[2..].Trim();
                return trimmed;
            })
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Take(maxCount)
            .ToList();

        return points;
    }
}

public sealed class DeterministicAgentChatService : IAgentChatService
{
    public bool IsConfigured => false;

    public Task<IReadOnlyList<string>> GeneratePointsAsync(
        string agentName,
        string roleInstruction,
        string verifiedFactsJson,
        int expectedPointCount,
        IReadOnlyList<string> deterministicFallback,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(deterministicFallback);
    }
}

public sealed class DeterministicPortfolioChatService : IPortfolioChatService
{
    public Task<CioChatResult> ProcessAsync(
        string question,
        IReadOnlyList<PortfolioHolding> currentHoldings,
        decimal stockCapPct,
        decimal sectorCapPct,
        string portfolioModel,
        string investmentScope,
        string incomeTaxSlab,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var holdings = ParsePlainTextHoldings(question);
        if (holdings.Count > 0)
            return Task.FromResult(new CioChatResult(
                $"I extracted {holdings.Count} holding(s). The deterministic review will populate the portfolio output tabs.",
                holdings));

        if (currentHoldings.Count == 0)
            return Task.FromResult(new CioChatResult(
                "Please provide holdings in plain text, for example: RELIANCE,Energy,40,2580,2475,2025-01-01"));

        var ticker = currentHoldings.FirstOrDefault(h =>
            question.Contains(h.Ticker, StringComparison.OrdinalIgnoreCase));
        if (ticker is not null)
        {
            var daysHeld = (DateTime.Today - ticker.BuyDate.ToDateTime(TimeOnly.MinValue)).Days;
            var bucket = daysHeld >= 365 ? "LTCG" : "STCG";
            return Task.FromResult(new CioChatResult(
                $"{ticker.Ticker}: {ticker.Sector}, {ticker.Quantity} shares, classified as {bucket}."));
        }

        return Task.FromResult(new CioChatResult(
            "I can answer only from the current verified portfolio facts. Ask about a ticker, concentration, or tax bucket."));
    }

    private static IReadOnlyList<PortfolioHolding> ParsePlainTextHoldings(string text)
    {
        var parsed = new List<PortfolioHolding>();
        foreach (var line in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var cells = line.Split([','], StringSplitOptions.TrimEntries);
            if (cells.Length >= 6 &&
                int.TryParse(cells[2], out var quantity) &&
                quantity > 0 &&
                decimal.TryParse(cells[3], System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture, out var avgPrice) &&
                decimal.TryParse(cells[4], System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture, out var currentPrice) &&
                DateOnly.TryParseExact(cells[5], "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var buyDate))
            {
                parsed.Add(new PortfolioHolding(cells[0], cells[1], quantity, avgPrice, currentPrice, buyDate));
            }
        }
        return parsed;
    }
}

public sealed class GroundedPortfolioChatService : IPortfolioChatService
{
    private readonly IChatClient _chatClient;

    public GroundedPortfolioChatService(IChatClient chatClient)
    {
        _chatClient = chatClient ?? throw new ArgumentNullException(nameof(chatClient));
    }

    public async Task<CioChatResult> ProcessAsync(
        string question,
        IReadOnlyList<PortfolioHolding> currentHoldings,
        decimal stockCapPct,
        decimal sectorCapPct,
        string portfolioModel,
        string investmentScope,
        string incomeTaxSlab,
        CancellationToken cancellationToken = default)
    {
        var context = JsonSerializer.Serialize(new
        {
            currentHoldings,
            stockCapPct,
            sectorCapPct,
            portfolioModel,
            investmentScope,
            incomeTaxSlab
        });
        var prompt = $$"""
You are the FolioPulse CIO assistant.
Extract portfolio holdings only when the user's text explicitly provides ticker, sector, quantity, average price, current price, and buy date.
Return JSON with exactly these fields: response, holdings.
Holdings must be an array of objects: ticker, sector, quantity, averageBuyPrice, currentPrice, buyDate (yyyy-MM-dd).
If no holdings are explicitly supplied, holdings must be an empty array.
Use only verified context. Do not invent holdings or market prices.
No leverage, margin, naked option selling, or guaranteed returns.
Context:
{{context}}
User:
{{question}}
""";

        try
        {
            var response = await _chatClient.GetResponseAsync(prompt, cancellationToken: cancellationToken);
            var text = response.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(text))
            {
                var jsonStart = text.IndexOf('{');
                var jsonEnd = text.LastIndexOf('}');
                if (jsonStart >= 0 && jsonEnd > jsonStart)
                {
                    using var document = JsonDocument.Parse(text[jsonStart..(jsonEnd + 1)]);
                    var root = document.RootElement;
                    var responseText = root.TryGetProperty("response", out var responseElement)
                        ? responseElement.GetString() ?? "I could not verify a portfolio response."
                        : "I could not verify a portfolio response.";
                    var holdings = new List<PortfolioHolding>();
                    if (root.TryGetProperty("holdings", out var holdingsElement) &&
                        holdingsElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in holdingsElement.EnumerateArray())
                        {
                            if (TryParseHolding(item, out var holding))
                                holdings.Add(holding);
                        }
                    }
                    return new CioChatResult(responseText, holdings.Count == 0 ? null : holdings);
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // Deterministic parser below keeps the app usable when the model fails.
        }

        return await new DeterministicPortfolioChatService().ProcessAsync(
            question, currentHoldings, stockCapPct, sectorCapPct,
            portfolioModel, investmentScope, incomeTaxSlab, cancellationToken);
    }

    private static bool TryParseHolding(JsonElement item, out PortfolioHolding holding)
    {
        holding = null!;
        if (!item.TryGetProperty("ticker", out var tickerElement) ||
            !item.TryGetProperty("sector", out var sectorElement) ||
            !item.TryGetProperty("quantity", out var quantityElement) ||
            !item.TryGetProperty("averageBuyPrice", out var averageElement) ||
            !item.TryGetProperty("currentPrice", out var currentElement) ||
            !item.TryGetProperty("buyDate", out var dateElement))
            return false;

        var ticker = tickerElement.GetString();
        var sector = sectorElement.GetString();
        if (string.IsNullOrWhiteSpace(ticker) || string.IsNullOrWhiteSpace(sector))
            return false;
        if (!quantityElement.TryGetInt32(out var quantity) || quantity <= 0)
            return false;
        if (!TryGetDecimal(averageElement, out var average) || average < 0 ||
            !TryGetDecimal(currentElement, out var current) || current < 0)
            return false;
        if (!DateOnly.TryParseExact(dateElement.GetString(), "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var buyDate))
            return false;

        holding = new PortfolioHolding(ticker.Trim(), sector.Trim(), quantity, average, current, buyDate);
        return true;
    }

    private static bool TryGetDecimal(JsonElement element, out decimal value)
    {
        value = 0m;
        if (element.ValueKind == JsonValueKind.Number)
            return element.TryGetDecimal(out value);
        return decimal.TryParse(element.GetString(), System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture, out value);
    }
}

public static class GroundingFacts
{
    public static string Serialize(object facts)
    {
        return JsonSerializer.Serialize(
            facts,
            facts.GetType(),
            new JsonSerializerOptions
            {
                WriteIndented = false
            });
    }
}
