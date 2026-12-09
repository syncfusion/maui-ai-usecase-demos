using AIDispatchLoadPlanner.Services.Ai;

namespace AIDispatchLoadPlanner.Services;

/// <summary>The only HTTP surface to the model. Returns the raw JSON text of the assistant message.</summary>
public interface IChatCompletionClient
{
    Task<AiResult<string>> CompleteJsonAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken);
}
