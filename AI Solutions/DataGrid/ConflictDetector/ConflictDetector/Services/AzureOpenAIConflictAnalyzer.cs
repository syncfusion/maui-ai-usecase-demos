using System.ClientModel;
using Azure;
using Azure.AI.OpenAI;
using ConflictDetector.Models;
using OpenAI.Chat;

namespace ConflictDetector.Services;

/// <summary>
/// Azure OpenAI conflict analyzer. Credentials follow the same placeholder
/// pattern as the duplicate-detection and multi-select ComboBox samples.
/// </summary>
public sealed class AzureOpenAIConflictAnalyzer : IConflictAnalyzer
{
    private const string Endpoint = "Your Endpoint";
    private const string ApiKey = "API key";
    private const string Deployment = "Your deployment name";

    private const int CandidateThreshold = 40;

    public async Task<IReadOnlyList<ConflictResult>> AnalyzeAsync(
        IReadOnlyList<Requirement> requirements,
        CancellationToken cancellationToken = default)
    {
        EnsureConfigured();
        if (requirements.Count < 2)
            throw new InvalidOperationException("At least two requirements are required.");

        var ids = requirements.Select(r => r.Id).ToArray();
        if (requirements.Count <= CandidateThreshold)
        {
            var json = await CompleteAsync(ConflictPromptBuilder.BuildUserMessage(requirements), cancellationToken);
            return ConflictResultNormalizer.Parse(json, ids);
        }

        var candidateJson = await CompleteAsync(BuildCandidatePrompt(requirements), cancellationToken);
        var candidates = ConflictResultNormalizer.Parse(candidateJson, ids);
        if (candidates.Count == 0)
            return candidates;

        var subsetIds = candidates
            .SelectMany(c => new[] { c.RequirementId, c.ConflictingRequirementId })
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var subset = requirements.Where(r => subsetIds.Contains(r.Id)).ToList();
        var validated = await CompleteAsync(
            "Validate only genuine contradictions in this candidate set. Drop pairs that do not conflict.\n"
            + ConflictPromptBuilder.BuildUserMessage(subset),
            cancellationToken);
        return ConflictResultNormalizer.Parse(validated, ids);
    }

    private static string BuildCandidatePrompt(IReadOnlyList<Requirement> requirements) =>
        "This is a large set. Identify potentially conflicting requirement pairs only. "
        + "Return the same JSON conflicts array. A later step will validate the pairs.\n"
        + ConflictPromptBuilder.BuildUserMessage(requirements);

    private static async Task<string> CompleteAsync(string userMessage, CancellationToken cancellationToken)
    {
        var client = new AzureOpenAIClient(new Uri(Endpoint), new AzureKeyCredential(ApiKey));
        var chat = client.GetChatClient(Deployment);
        var messages = new List<ChatMessage>
        {
            new SystemChatMessage(ConflictPromptBuilder.SystemPrompt),
            new UserChatMessage(userMessage)
        };

        var options = new ChatCompletionOptions
        {
            Temperature = 0f,
            ResponseFormat = ChatResponseFormat.CreateJsonObjectFormat()
        };

        ChatCompletion completion;
        try
        {
            completion = await chat.CompleteChatAsync(messages, options, cancellationToken);
        }
        catch (ClientResultException ex) when (ex.Status == 401)
        {
            throw new InvalidOperationException(
                "Azure OpenAI returned 401. The API key must belong to the same resource as the endpoint.", ex);
        }
        catch (ClientResultException ex) when (ex.Status == 404)
        {
            throw new InvalidOperationException(
                $"Azure OpenAI returned 404. Deployment '{Deployment}' was not found on this resource.", ex);
        }

        var json = string.Concat(completion.Content.Select(p => p.Text ?? ""));
        if (string.IsNullOrWhiteSpace(json))
            throw new InvalidOperationException("Azure OpenAI returned an empty response.");
        return json;
    }

    private static void EnsureConfigured()
    {
        if (Endpoint.Contains("Your Endpoint", StringComparison.OrdinalIgnoreCase) ||
            ApiKey.Contains("API key", StringComparison.OrdinalIgnoreCase) ||
            Deployment.Contains("Your deployment", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Azure OpenAI is not configured. Set the endpoint, API key, and deployment in AzureOpenAIConflictAnalyzer.");
        }
    }
}
