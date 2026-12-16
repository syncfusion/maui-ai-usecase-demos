using Azure;
using Azure.AI.OpenAI;

namespace AIMapVisualization.Services;

public abstract class AzureBaseService
{
	// Replace these placeholders with your Azure OpenAI endpoint, deployment name and API key.

	protected static bool IsConfigured =>
		!string.IsNullOrWhiteSpace(Endpoint) &&
		!string.IsNullOrWhiteSpace(DeploymentName) &&
		!string.IsNullOrWhiteSpace(ApiKey);

	protected static AzureOpenAIClient CreateClient()
	{
		if (!IsConfigured)
		{
			throw new AIServiceException("Azure OpenAI credentials are not configured.");
		}

		if (!Uri.TryCreate(Endpoint, UriKind.Absolute, out var endpointUri))
		{
			throw new AIServiceException("Azure OpenAI endpoint is not a valid absolute URL.");
		}

		return new AzureOpenAIClient(endpointUri, new AzureKeyCredential(ApiKey));
	}
}
