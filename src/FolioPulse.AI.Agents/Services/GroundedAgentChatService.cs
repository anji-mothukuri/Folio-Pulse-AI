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
        int expectedPointCount,
        IReadOnlyList<string> deterministicFallback,
        CancellationToken cancellationToken = default)
    {
        var prompt = new StringBuilder()
            .AppendLine($"You are the {agentName}.")
            .AppendLine(roleInstruction)
            .AppendLine("Use only these verified facts. Do not calculate or invent portfolio values.")
            .AppendLine("Do not invent tickers, prices, tax rules, sectors, target allocations, or investment recommendations.")
            .AppendLine("Use educational language and never present a guaranteed return.")
            .AppendLine($"Return exactly {expectedPointCount} concise bullet points.")
            .AppendLine("Return one point per line with no numbering, no headings, and no extra text.")
            .AppendLine("Verified facts:")
            .AppendLine(verifiedFactsJson)
            .ToString();

        try
        {
            var response = await _chatClient.GetResponseAsync(
                prompt,
                cancellationToken: cancellationToken);
            var points = ParsePoints(response.Text, expectedPointCount);
            if (points.Count == expectedPointCount)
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

    private static IReadOnlyList<string> ParsePoints(string? text, int expectedCount)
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
            .Take(expectedCount)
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
