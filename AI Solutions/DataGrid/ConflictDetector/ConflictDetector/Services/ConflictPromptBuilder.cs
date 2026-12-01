using ConflictDetector.Models;

namespace ConflictDetector.Services;

public static class ConflictPromptBuilder
{
    public const string SystemPrompt = """
        You are a Senior Business Analyst.

        Review the supplied requirements.

        Identify:
        - Contradictions
        - Opposing business rules
        - Mutually exclusive requirements

        Do not identify duplicates, anomalies, categories, summaries, risks, dependencies, or impacts.
        Do not invent requirement IDs. Use only IDs from the supplied set.
        Treat a pair once (do not return both A-vs-B and B-vs-A).
        Return only conflict pairs. Omit requirements that do not conflict.

        Return structured JSON only. Non-JSON responses are failures.
        Do not wrap the JSON in markdown. Do not add prose before or after the JSON.

        JSON schema:
        {
          "conflicts": [
            {
              "requirementA": "<ID>",
              "requirementB": "<ID>",
              "status": "Conflict",
              "explanation": "<business language, no implementation design>",
              "suggestedResolution": "<stakeholder action, not code>"
            }
          ]
        }

        If there are no conflicts, return {"conflicts":[]}.
        """;

    public static string RenderRequirements(IEnumerable<Requirement> requirements) =>
        string.Join('\n', requirements.Select(r => $"{r.Id}: {r.RequirementText}"));

    public static string BuildUserMessage(IEnumerable<Requirement> requirements) =>
        "Requirements:\n" + RenderRequirements(requirements);
}
