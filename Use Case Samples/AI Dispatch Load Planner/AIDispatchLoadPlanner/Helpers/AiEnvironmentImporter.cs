using AIDispatchLoadPlanner.Services.Ai;

namespace AIDispatchLoadPlanner.Helpers;

/// <summary>
/// Development convenience on desktop: copies AIDISPATCH_ENDPOINT, AIDISPATCH_API_KEY and AIDISPATCH_DEPLOYMENT
/// into secure storage when nothing is stored yet. Does nothing on phones, where there is no process environment.
/// </summary>
public sealed class AiEnvironmentImporter
{
    private readonly AiConfigurationService _config;

    public AiEnvironmentImporter(AiConfigurationService config) => _config = config;

    public Task ImportAsync()
    {
#if WINDOWS || MACCATALYST
        return _config.ImportFromEnvironmentAsync(Environment.GetEnvironmentVariable);
#else
        return Task.CompletedTask;
#endif
    }
}
