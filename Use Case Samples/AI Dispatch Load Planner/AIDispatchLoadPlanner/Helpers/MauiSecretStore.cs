using AIDispatchLoadPlanner.Services;

namespace AIDispatchLoadPlanner.Helpers;

/// <summary>Adapts MAUI <see cref="SecureStorage"/> to the pure <see cref="ISecretStore"/>.</summary>
internal sealed class MauiSecretStore : ISecretStore
{
    public Task<string?> GetAsync(string key) => SecureStorage.Default.GetAsync(key);
    public Task SetAsync(string key, string value) => SecureStorage.Default.SetAsync(key, value);
    public void Remove(string key) => SecureStorage.Default.Remove(key);
}

/// <summary>Reads the seed JSON from the app package (Resources/Raw).</summary>
internal sealed class MauiSeedSource : ISeedSource
{
    public const string FileName = "dispatch-seed.json";
    public Task<Stream> OpenSeedAsync() => FileSystem.OpenAppPackageFileAsync(FileName);
}
