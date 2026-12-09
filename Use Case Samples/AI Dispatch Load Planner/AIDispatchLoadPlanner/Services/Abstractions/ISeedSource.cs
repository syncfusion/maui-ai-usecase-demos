namespace AIDispatchLoadPlanner.Services;

/// <summary>Opens the bundled seed JSON. The MAUI app reads it from the app package; tests read it from disk.</summary>
public interface ISeedSource
{
    Task<Stream> OpenSeedAsync();
}
