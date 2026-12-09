using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SmartVehicleCare.Services;

/// <summary>
/// Calls an OpenAI-compatible chat completions endpoint (Azure OpenAI, OpenAI or any compatible API).
/// Credentials come from environment variables, never from source code or the app UI:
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

    // The endpoint can be a base URL (…/v1) or the full chat completions URL.
    private static string ChatCompletionsUrl =>
        BaseEndpoint.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)
            ? BaseEndpoint
            : $"{BaseEndpoint}/chat/completions";

    internal string? LastError       { get; private set; }
    internal string  LastRawResponse { get; private set; } = string.Empty;

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    internal async Task<string> GetResultsFromAI(string userPrompt, string systemMessage = "You are a helpful assistant.", bool captureDiagnostics = false, CancellationToken cancellationToken = default)
    {
        LastError = null;
        if (captureDiagnostics) LastRawResponse = string.Empty;
        try
        {
            if (!IsConfigured)
            {
                LastError = "AI is not configured. Set the API_ENDPOINT, API_KEY and API_DEPLOYMENT_NAME environment variables, then restart the app.";
                System.Diagnostics.Debug.WriteLine($"[AzureAI] {LastError}");
                return string.Empty;
            }

            var body = new
            {
                model    = DeploymentName,
                messages = new object[]
                {
                    new { role = "system", content = systemMessage },
                    new { role = "user",   content = userPrompt },
                },
                max_completion_tokens = 8000,
            };

            var request = new HttpRequestMessage(HttpMethod.Post, ChatCompletionsUrl);
            // Send both auth styles so Azure-style (api-key) and OpenAI-style (Bearer) endpoints accept the request.
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ApiKey);
            request.Headers.Add("api-key", ApiKey);
            request.Content = new StringContent(
                JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            var response = await Http.SendAsync(request, cancellationToken);
            var raw      = await response.Content.ReadAsStringAsync(cancellationToken);
            if (captureDiagnostics) LastRawResponse = raw; // capture for diagnostics only when requested

            if (!response.IsSuccessStatusCode)
            {
                LastError = $"HTTP {(int)response.StatusCode} — {raw[..Math.Min(120, raw.Length)]}";
                System.Diagnostics.Debug.WriteLine($"[AzureAI] {LastError}");
                return string.Empty;
            }

            // Parse choices[0].message.content from the OpenAI response envelope
            var doc     = JsonDocument.Parse(raw);
            if (!doc.RootElement.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
            {
                LastError = $"No 'choices' in response or choices array is empty. Raw: {raw[..Math.Min(300, raw.Length)]}";
                return string.Empty;
            }
            var content = choices[0]
                             .GetProperty("message")
                             .GetProperty("content")
                             .GetString() ?? string.Empty;

            // Strip any code fences the model may have added
            content = Regex.Replace(content, @"^```(?:json)?\s*", string.Empty, RegexOptions.Multiline);
            content = Regex.Replace(content, @"```\s*$",          string.Empty, RegexOptions.Multiline);
            content = content.Trim();

            System.Diagnostics.Debug.WriteLine($"[AzureAI] Response: {content[..Math.Min(200, content.Length)]}");
            return content;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            System.Diagnostics.Debug.WriteLine($"[AzureAI] Exception: {ex.Message}");
            return string.Empty;
        }
    }
}
