using System.ClientModel;
using Azure;
using Azure.AI.OpenAI;
using ConflictDetector.Models;
using OpenAI.Chat;

namespace ConflictDetector.Services;

/// <summary>
/// Azure OpenAI conflict analyzer. Settings are read from the AZURE_OPENAI_ENDPOINT,
/// AZURE_OPENAI_API_KEY and AZURE_OPENAI_DEPLOYMENT_NAME environment variables.
/// </summary>
public sealed class AzureOpenAIConflictAnalyzer : IConflictAnalyzer
{
    private const int CandidateThreshold = 40;

    private string Endpoint => Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT") ?? string.Empty;
    private string ApiKey => Environment.GetEnvironmentVariable("AZURE_OPENAI_API_KEY") ?? string.Empty;
    private string DeploymentName => Environment.GetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT_NAME") ?? string.Empty;

    private bool IsConfigured =>
        Uri.TryCreate(Endpoint, UriKind.Absolute, out _) &&
        !string.IsNullOrWhiteSpace(ApiKey) &&
        !string.IsNullOrWhiteSpace(DeploymentName);

    public async Task<IReadOnlyList<ConflictResult>> AnalyzeAsync(
        IReadOnlyList<Requirement> requirements,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
            throw new InvalidOperationException(
                "Azure OpenAI is not configured. Set AZURE_OPENAI_ENDPOINT, AZURE_OPENAI_API_KEY and AZURE_OPENAI_DEPLOYMENT_NAME.");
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

    private async Task<string> CompleteAsync(string userMessage, CancellationToken cancellationToken)
    {
        var client = new AzureOpenAIClient(new Uri(Endpoint), new AzureKeyCredential(ApiKey));
        var chat = client.GetChatClient(DeploymentName);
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
                $"Azure OpenAI returned 404. Deployment '{DeploymentName}' was not found on this resource.", ex);
        }
        catch (ClientResultException ex) when (ex.Status == 429)
        {
            throw new InvalidOperationException(
                "Azure OpenAI is limiting requests for this deployment (HTTP 429). Wait a minute and try again.", ex);
        }
        catch (ClientResultException ex) when (ex.Status == 400 && IsContentFilterResponse(ex))
        {
            throw new InvalidOperationException(
                "Azure OpenAI's content filter blocked the request. Review the requirement text and try again.", ex);
        }
        catch (ClientResultException ex)
        {
            throw new InvalidOperationException($"Azure OpenAI request failed with HTTP {ex.Status}.", ex);
        }
        catch (Exception ex) when (ex is TaskCanceledException or TimeoutException && !cancellationToken.IsCancellationRequested)
        {
            throw new InvalidOperationException(
                "The Azure OpenAI request timed out. Try again, or analyze a smaller set of requirements.", ex);
        }

        if (completion.FinishReason == ChatFinishReason.ContentFilter)
            throw new InvalidOperationException(
                "Azure OpenAI's content filter stopped the response. Review the requirement text and try again.");

        var json = string.Concat(completion.Content.Select(p => p.Text ?? ""));
        if (string.IsNullOrWhiteSpace(json))
            throw new InvalidOperationException("Azure OpenAI returned an empty response.");
        return json;
    }

    private static bool IsContentFilterResponse(ClientResultException ex) =>
        ex.GetRawResponse()?.Content.ToString().Contains("content_filter", StringComparison.OrdinalIgnoreCase) == true;
}
