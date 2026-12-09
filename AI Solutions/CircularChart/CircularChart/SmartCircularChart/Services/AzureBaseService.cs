namespace SmartCircularChart;

public abstract class AzureBaseService
{
	protected const string Endpoint = "AZURE_OPENAI_ENDPOINT";
    protected const string DeploymentName = "AZURE_OPENAI_DEPLOYMENT";
    protected const string ApiKey = "AZURE_OPENAI_KEY";


    protected static bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Endpoint) &&
        !string.IsNullOrWhiteSpace(DeploymentName) &&
        !string.IsNullOrWhiteSpace(ApiKey);

    protected static Uri GetChatCompletionsUri()
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException("Azure OpenAI credentials are not configured.");
        }

        if (!Uri.TryCreate(Endpoint, UriKind.Absolute, out var endpointUri))
        {
            throw new InvalidOperationException("Azure OpenAI endpoint is not a valid absolute URL.");
        }

        return new Uri($"{endpointUri.AbsoluteUri.TrimEnd('/')}/openai/deployments/{DeploymentName}/chat/completions?api-version=2024-08-01-preview");
    }
}
