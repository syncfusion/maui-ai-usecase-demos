using System.Net.Http.Json;
using System.Text.Json;

namespace AIDispatchLoadPlanner.Services.Ai;

/// <summary>
/// Azure OpenAI (or compatible) chat client. Endpoint is the base URL (for Azure AI Foundry this ends in
/// <c>/openai/v1</c>); requests go to <c>{endpoint}/chat/completions</c> with the deployment as the model.
/// Secrets are never logged or included in failure messages.
/// </summary>
public sealed class AzureOpenAIChatClient : IChatCompletionClient
{
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromMinutes(2);

    private readonly HttpClient _http;
    private readonly AiConfigurationService _config;
    private readonly TimeSpan _timeout;

    public AzureOpenAIChatClient(HttpClient http, AiConfigurationService config, TimeSpan? timeout = null)
    {
        _http = http;
        _config = config;
        _timeout = timeout ?? DefaultTimeout;
    }

    public async Task<AiResult<string>> CompleteJsonAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken)
    {
        var config = await _config.GetAsync();
        if (config is null)
            return AiResult<string>.Fail(AiFailureKind.MissingCredentials, "AI is not configured. Add an endpoint, API key and deployment.");

        using var timeoutCts = new CancellationTokenSource(_timeout);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, BuildRequestUri(config));
            request.Headers.Add("api-key", config.ApiKey);
            request.Content = JsonContent.Create(new
            {
                model = config.Deployment,
                response_format = new { type = "json_object" },
                messages = new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt }
                }
            });

            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linked.Token);
            if (!response.IsSuccessStatusCode)
            {
                var status = (int)response.StatusCode;
                var detail = await ReadErrorMessageAsync(response, linked.Token);
                return AiResult<string>.Fail(
                    AiFailureKind.HttpError,
                    detail.Length == 0 ? $"The AI service returned HTTP {status}." : detail,
                    status);
            }

            await using var body = await response.Content.ReadAsStreamAsync(linked.Token);
            using var doc = await JsonDocument.ParseAsync(body, cancellationToken: linked.Token);
            var content = ExtractContent(doc.RootElement);
            return string.IsNullOrWhiteSpace(content)
                ? AiResult<string>.Invalid(InvalidReason.EmptyResponse, "The AI service returned an empty response.")
                : AiResult<string>.Success(content);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AiResult<string>.Fail(AiFailureKind.Timeout, "The AI service did not respond within two minutes.");
        }
        catch (OperationCanceledException)
        {
            return cancellationToken.IsCancellationRequested
                ? AiResult<string>.Fail(AiFailureKind.Cancelled, "The request was cancelled.")
                : AiResult<string>.Fail(AiFailureKind.Timeout, "The AI service did not respond in time.");
        }
        catch (HttpRequestException)
        {
            return AiResult<string>.Fail(AiFailureKind.NetworkError, "Could not reach the AI service.");
        }
        catch (JsonException)
        {
            return AiResult<string>.Invalid(InvalidReason.MalformedJson, "The AI service returned an unreadable response.");
        }
    }

    private static string? ExtractContent(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("choices", out var choices) ||
            choices.ValueKind != JsonValueKind.Array || choices.GetArrayLength() == 0)
            return null;

        var first = choices[0];
        return first.TryGetProperty("message", out var message) &&
               message.TryGetProperty("content", out var content) &&
               content.ValueKind == JsonValueKind.String
            ? content.GetString()
            : null;
    }

    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (body.Length == 0) return "";

            using var document = JsonDocument.Parse(body);
            if (document.RootElement.TryGetProperty("error", out var error) &&
                error.TryGetProperty("message", out var message) &&
                message.ValueKind == JsonValueKind.String)
                return LimitError(message.GetString());

            return LimitError(body);
        }
        catch (JsonException)
        {
            return "The AI service returned an invalid error response.";
        }
        catch (OperationCanceledException)
        {
            return "The AI service returned an error before its details could be read.";
        }
    }

    private static string LimitError(string? value)
    {
        var text = string.IsNullOrWhiteSpace(value) ? "" : value.Trim();
        return text.Length <= 500 ? text : text[..500] + "...";
    }

    private static Uri BuildRequestUri(AiConfiguration config)
    {
        var endpoint = config.Endpoint.TrimEnd('/');
        if (endpoint.EndsWith("/openai/v1", StringComparison.OrdinalIgnoreCase))
            return new Uri($"{endpoint}/chat/completions");

        if (Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) &&
            uri.Host.EndsWith(".openai.azure.com", StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrEmpty(uri.AbsolutePath.Trim('/')))
            return new Uri($"{endpoint}/openai/v1/chat/completions");

        return new Uri($"{endpoint}/chat/completions");
    }
}
