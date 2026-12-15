using System.Text.Json;

namespace AIMapVisualization.Services;

/// <summary>
/// Azure OpenAI settings read from developer-managed sources outside source control.
/// Environment variables win over the optional appsettings.local.json asset.
/// </summary>
public sealed class AzureOpenAIOptions
{
	public const string LocalSettingsFile = "appsettings.local.json";
	public const int DefaultTimeoutSeconds = 30;

	public string Endpoint { get; init; } = string.Empty;

	public string DeploymentName { get; init; } = string.Empty;

	public string ApiKey { get; init; } = string.Empty;

	/// <summary>Optional. When empty, the SDK default API version is used.</summary>
	public string ApiVersion { get; init; } = string.Empty;

	public int TimeoutSeconds { get; init; } = DefaultTimeoutSeconds;

	public static async Task<AzureOpenAIOptions> LoadAsync()
	{
		JsonElement? file = await ReadLocalSettingsAsync();

		string Read(string envName, string jsonName)
		{
			string? value = Environment.GetEnvironmentVariable(envName);
			if (string.IsNullOrWhiteSpace(value) &&
				file is { } root &&
				root.TryGetProperty(jsonName, out JsonElement element) &&
				element.ValueKind is JsonValueKind.String or JsonValueKind.Number)
			{
				value = element.ToString();
			}

			return value?.Trim() ?? string.Empty;
		}

		string timeout = Read("AZURE_OPENAI_TIMEOUT_SECONDS", "TimeoutSeconds");

		return new AzureOpenAIOptions
		{
			Endpoint = Read("AZURE_OPENAI_ENDPOINT", "Endpoint"),
			DeploymentName = Read("AZURE_OPENAI_DEPLOYMENT", "DeploymentName"),
			ApiKey = Read("AZURE_OPENAI_KEY", "ApiKey"),
			ApiVersion = Read("AZURE_OPENAI_API_VERSION", "ApiVersion"),
			TimeoutSeconds = int.TryParse(timeout, out int seconds) && seconds > 0 ? seconds : DefaultTimeoutSeconds
		};
	}

	/// <summary>Returns a user-facing message for the first problem found, or null when the settings are usable.</summary>
	public string? Validate()
	{
		if (string.IsNullOrWhiteSpace(Endpoint) || string.IsNullOrWhiteSpace(DeploymentName) || string.IsNullOrWhiteSpace(ApiKey))
		{
			return "Azure OpenAI is not configured. Set AZURE_OPENAI_ENDPOINT, AZURE_OPENAI_DEPLOYMENT and AZURE_OPENAI_KEY, " +
				$"or add them to Resources/Raw/{LocalSettingsFile}. See the README for details.";
		}

		if (!Uri.TryCreate(Endpoint, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps)
		{
			return "The Azure OpenAI endpoint must be an absolute https URL, for example https://my-resource.openai.azure.com/.";
		}

		return null;
	}

	private static async Task<JsonElement?> ReadLocalSettingsAsync()
	{
		try
		{
			await using Stream stream = await FileSystem.OpenAppPackageFileAsync(LocalSettingsFile);
			using JsonDocument document = await JsonDocument.ParseAsync(stream);
			return document.RootElement.Clone();
		}
		catch (FileNotFoundException)
		{
			return null;
		}
		catch (JsonException ex)
		{
			throw new AIServiceException($"{LocalSettingsFile} is not valid JSON.", ex);
		}
	}
}
