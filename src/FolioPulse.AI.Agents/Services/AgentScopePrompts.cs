namespace FolioPulse.AI.Agents.Services;

public static class AgentScopePrompts
{
    public static string Load(string promptName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(promptName);
        var fileName = $"{promptName}.md";
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "AgentPrompts", fileName),
            Path.Combine(Directory.GetCurrentDirectory(), "AgentPrompts", fileName),
            Path.Combine(Directory.GetCurrentDirectory(), "src", "FolioPulse.AI.Agents", "AgentPrompts", fileName)
        };

        foreach (var candidate in candidates.Where(File.Exists))
            return File.ReadAllText(candidate).Trim();

        throw new FileNotFoundException(
            $"Agent scope prompt '{fileName}' was not found. Expected it under AgentPrompts.",
            fileName);
    }
}
