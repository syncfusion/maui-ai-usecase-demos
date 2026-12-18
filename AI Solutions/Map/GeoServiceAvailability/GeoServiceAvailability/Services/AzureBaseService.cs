using Azure;
using Azure.AI.OpenAI;

namespace GeoServiceAvailability.Services;

/// <summary>Raised for AI configuration, connectivity and invalid-response failures. The message is safe to show to the user.</summary>
public sealed class AIServiceException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Azure OpenAI configuration, kept apart from the business logic. Nothing is hardcoded: credentials come from environment variables.</summary>
public abstract class AzureBaseService
{
	// Read from the AZURE_OPENAI_ENDPOINT, AZURE_OPENAI_DEPLOYMENT_NAME and AZURE_OPENAI_API_KEY environment variables.
	protected static readonly string Endpoint = Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT") ?? string.Empty;
	protected static readonly string DeploymentName = Environment.GetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT_NAME") ?? string.Empty;
	protected static readonly string ApiKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_API_KEY") ?? string.Empty;

	protected static bool IsConfigured =>
		!string.IsNullOrWhiteSpace(Endpoint) &&
		!string.IsNullOrWhiteSpace(DeploymentName) &&
		!string.IsNullOrWhiteSpace(ApiKey);

	protected static AzureOpenAIClient CreateClient()
	{
		if (!IsConfigured)
		{
			throw new AIServiceException("Azure OpenAI credentials are not configured. Set AZURE_OPENAI_ENDPOINT, AZURE_OPENAI_DEPLOYMENT_NAME and AZURE_OPENAI_API_KEY.");
		}

		if (!Uri.TryCreate(Endpoint, UriKind.Absolute, out var endpointUri))
		{
			throw new AIServiceException("Azure OpenAI endpoint is not a valid absolute URL.");
		}

		return new AzureOpenAIClient(endpointUri, new AzureKeyCredential(ApiKey));
	}
}
