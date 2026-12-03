namespace ConflictDetector.Services;

/// <summary>
/// Azure OpenAI settings. Either assign the values directly in <see cref="Direct"/>
/// or leave them as placeholders and set the environment variables
/// AZURE_OPENAI_ENDPOINT, AZURE_OPENAI_API_KEY and AZURE_OPENAI_DEPLOYMENT.
/// Environment variables take precedence over direct values.
/// </summary>
public sealed record AzureOpenAISettings(string Endpoint, string ApiKey, string Deployment)
{
    public const string EndpointVariable = "AZURE_OPENAI_ENDPOINT";
    public const string ApiKeyVariable = "AZURE_OPENAI_API_KEY";
    public const string DeploymentVariable = "AZURE_OPENAI_DEPLOYMENT";

    // Option 1: direct configuration (do not commit real keys).
    public static AzureOpenAISettings Direct { get; } =
        new("Your Endpoint", "API key", "Your deployment name");

    // Option 2: environment variables, falling back to the direct values.
    public static AzureOpenAISettings Load() => new(
        Pick(EndpointVariable, Direct.Endpoint),
        Pick(ApiKeyVariable, Direct.ApiKey),
        Pick(DeploymentVariable, Direct.Deployment));

    public bool IsConfigured =>
        Uri.TryCreate(Endpoint, UriKind.Absolute, out _) &&
        !string.IsNullOrWhiteSpace(ApiKey) &&
        !ApiKey.Equals("API key", StringComparison.OrdinalIgnoreCase) &&
        !string.IsNullOrWhiteSpace(Deployment) &&
        !Deployment.Contains("Your deployment", StringComparison.OrdinalIgnoreCase);

    private static string Pick(string variable, string fallback)
    {
        var value = Environment.GetEnvironmentVariable(variable);
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}
