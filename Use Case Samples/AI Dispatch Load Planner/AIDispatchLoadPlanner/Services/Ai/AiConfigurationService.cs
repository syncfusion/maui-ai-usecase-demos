using AIDispatchLoadPlanner.Models;

namespace AIDispatchLoadPlanner.Services.Ai;

public sealed record AiConfiguration(string Endpoint, string ApiKey, string Deployment);

/// <summary>Reads and writes AI endpoint, key and deployment through <see cref="ISecretStore"/>. Never logs values.</summary>
public sealed class AiConfigurationService
{
    public const string EndpointKey = "AIDISPATCH_ENDPOINT";
    public const string ApiKeyKey = "AIDISPATCH_API_KEY";
    public const string DeploymentKey = "AIDISPATCH_DEPLOYMENT";

    private readonly ISecretStore _store;

    public AiConfigurationService(ISecretStore store) => _store = store;

    /// <summary>Raised after the stored configuration changed (saved, cleared or imported).</summary>
    public event EventHandler? Changed;

    /// <summary>Returns the stored configuration. Never throws.</summary>
    public async Task<AiConfiguration?> GetAsync()
    {
        try
        {
            var endpoint = await _store.GetAsync(EndpointKey);
            var key = await _store.GetAsync(ApiKeyKey);
            var deployment = await _store.GetAsync(DeploymentKey);
            if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(deployment))
                return null;
            return new AiConfiguration(endpoint, key, deployment);
        }
        catch (Exception)
        {
            // Secure storage can be unavailable on a platform; report it as "not configured".
            return null;
        }
    }

    public async Task<bool> IsConfiguredAsync() => await GetAsync() is not null;

    public async Task<Result> SaveAsync(string? endpoint, string? apiKey, string? deployment)
    {
        var errors = new List<string>();
        var cleanEndpoint = (endpoint ?? "").Trim().TrimEnd('/');
        if (!IsAllowedEndpoint(cleanEndpoint)) errors.Add("Endpoint must be an https URL (http is allowed only for localhost).");
        if (string.IsNullOrWhiteSpace(apiKey)) errors.Add("API key is required.");
        if (string.IsNullOrWhiteSpace(deployment)) errors.Add("Deployment name is required.");
        if (errors.Count > 0) return Result.Failure(errors);

        try
        {
            await _store.SetAsync(EndpointKey, cleanEndpoint);
            await _store.SetAsync(ApiKeyKey, apiKey!.Trim());
            await _store.SetAsync(DeploymentKey, deployment!.Trim());
            Changed?.Invoke(this, EventArgs.Empty);
            return Result.Success();
        }
        catch (Exception)
        {
            return Result.Failure("Could not save the AI settings to secure storage.");
        }
    }

    public void Clear()
    {
        _store.Remove(EndpointKey);
        _store.Remove(ApiKeyKey);
        _store.Remove(DeploymentKey);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Development convenience: when nothing is stored yet, copy the three environment variables into
    /// secure storage. Returns true when an import happened. Callers pass the reader only on desktop.
    /// </summary>
    public async Task<bool> ImportFromEnvironmentAsync(Func<string, string?> readEnvironment)
    {
        if (await IsConfiguredAsync()) return false;
        var result = await SaveAsync(readEnvironment(EndpointKey), readEnvironment(ApiKeyKey), readEnvironment(DeploymentKey));
        return result.IsSuccess;
    }

    public static bool IsAllowedEndpoint(string? endpoint)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme == Uri.UriSchemeHttps) return true;
        return uri.Scheme == Uri.UriSchemeHttp && (uri.IsLoopback || uri.Host == "localhost");
    }
}
