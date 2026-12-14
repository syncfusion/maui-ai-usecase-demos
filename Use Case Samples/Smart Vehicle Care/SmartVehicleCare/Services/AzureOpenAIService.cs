using System.ClientModel;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using OpenAI;

namespace SmartVehicleCare.Services;

/// <summary>
/// Calls an OpenAI-compatible chat endpoint (Azure OpenAI /openai/v1, OpenAI or any compatible API)
/// through IChatClient. Credentials come from environment variables, never from source code or the app UI:
/// API_ENDPOINT, API_KEY and API_DEPLOYMENT_NAME.
/// </summary>
internal class AzureOpenAIService
{
    // Environment.GetEnvironmentVariable takes the variable NAME, never the key value.
    private static readonly string BaseEndpoint =
        Environment.GetEnvironmentVariable("API_ENDPOINT")?.Trim().TrimEnd('/') ?? string.Empty;
    private static readonly string ApiKey =
        Environment.GetEnvironmentVariable("API_KEY")?.Trim() ?? string.Empty;
    private static readonly string DeploymentName =
        Environment.GetEnvironmentVariable("API_DEPLOYMENT_NAME")?.Trim() ?? string.Empty;

    internal static bool HasApiKey => ApiKey.Length > 0;
    internal static bool HasEndpoint => BaseEndpoint.Length > 0;
    internal static bool IsConfigured => HasApiKey && HasEndpoint && DeploymentName.Length > 0;

    private const string ChatCompletionsSuffix = "/chat/completions";

    // Resolves the base URL the SDK posts "chat/completions" to.
    // Azure OpenAI's v1 API lives under /openai/v1/; a bare resource host returns 404 "Resource not found".
    internal static string ResolveBaseEndpoint(string endpoint)
    {
        var value = endpoint.Trim().TrimEnd('/');
        if (value.EndsWith(ChatCompletionsSuffix, StringComparison.OrdinalIgnoreCase))
            value = value[..^ChatCompletionsSuffix.Length].TrimEnd('/');

        var uri = new Uri(value);
        var isAzureOpenAIHost = uri.Host.EndsWith(".openai.azure.com", StringComparison.OrdinalIgnoreCase)
            || uri.Host.EndsWith(".cognitiveservices.azure.com", StringComparison.OrdinalIgnoreCase);
        if (isAzureOpenAIHost && !uri.AbsolutePath.Contains("/openai", StringComparison.OrdinalIgnoreCase))
            value += "/openai/v1";

        // The trailing slash is required, or the SDK's relative "chat/completions" replaces the last segment.
        return value + "/";
    }

    // Shared client: the SDK expects the base URL and appends the chat path itself.
    private static readonly Lazy<IChatClient?> SharedChatClient = new(() =>
    {
        if (!IsConfigured) return null;

        var baseEndpoint = ResolveBaseEndpoint(BaseEndpoint);
        System.Diagnostics.Debug.WriteLine($"[AzureAI] Chat endpoint: {baseEndpoint}chat/completions");

        return new OpenAIClient(
                new ApiKeyCredential(ApiKey),
                new OpenAIClientOptions { Endpoint = new Uri(baseEndpoint) })
            .GetChatClient(DeploymentName)
            .AsIChatClient();
    });

    internal string? LastError       { get; private set; }
    internal string  LastRawResponse { get; private set; } = string.Empty;

    internal async Task<string> GetResultsFromAI(string userPrompt, string systemMessage = "You are a helpful assistant.", bool captureDiagnostics = false, CancellationToken cancellationToken = default)
    {
        LastError = null;
        if (captureDiagnostics) LastRawResponse = string.Empty;
        try
        {
            if (SharedChatClient.Value is not { } chatClient)
            {
                LastError = "AI is not configured. Set the API_ENDPOINT, API_KEY and API_DEPLOYMENT_NAME environment variables, then restart the app.";
                System.Diagnostics.Debug.WriteLine($"[AzureAI] {LastError}");
                return string.Empty;
            }

            var messages = new List<ChatMessage>
            {
                new(ChatRole.System, systemMessage),
                new(ChatRole.User, userPrompt),
            };
            var options = new ChatOptions { MaxOutputTokens = 8000 };

            var response = await chatClient.GetResponseAsync(messages, options, cancellationToken);
            var raw = response.Text ?? string.Empty;
            if (captureDiagnostics) LastRawResponse = raw; // response text, captured for diagnostics only when requested

            // Strip any code fences the model may have added
            var content = Regex.Replace(raw, @"^```(?:json)?\s*", string.Empty, RegexOptions.Multiline);
            content = Regex.Replace(content, @"```\s*$",          string.Empty, RegexOptions.Multiline);
            content = content.Trim();

            System.Diagnostics.Debug.WriteLine($"[AzureAI] Response: {content[..Math.Min(200, content.Length)]}");
            return content;
        }
        catch (ClientResultException ex)
        {
            LastError = $"HTTP {ex.Status} — {ex.Message}";
            System.Diagnostics.Debug.WriteLine($"[AzureAI] {LastError}");
            return string.Empty;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            System.Diagnostics.Debug.WriteLine($"[AzureAI] Exception: {ex.Message}");
            return string.Empty;
        }
    }
}
