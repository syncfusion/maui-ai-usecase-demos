using AIMapVisualization.Models;

namespace AIMapVisualization.Services;

public interface IAIIntentService
{
	/// <summary>Returns a message describing missing or invalid configuration, or null when the service is ready.</summary>
	Task<string?> GetConfigurationErrorAsync(CancellationToken cancellationToken = default);

	/// <summary>
	/// Converts a natural-language query into validated search instructions or an unsupported-query message.
	/// </summary>
	/// <exception cref="AIServiceException">Configuration, network, authentication, timeout or invalid-response failure.</exception>
	Task<SearchIntentResult> InterpretAsync(string query, CancellationToken cancellationToken = default);
}

/// <summary>A failure whose message is safe to show to the user.</summary>
public sealed class AIServiceException : Exception
{
	public AIServiceException(string message, Exception? innerException = null)
		: base(message, innerException)
	{
	}
}
