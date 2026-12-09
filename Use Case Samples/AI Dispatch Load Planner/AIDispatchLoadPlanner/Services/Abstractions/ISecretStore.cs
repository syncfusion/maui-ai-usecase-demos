namespace AIDispatchLoadPlanner.Services;

/// <summary>Secure key/value storage. The MAUI app adapts <c>SecureStorage</c>; tests use an in-memory fake.</summary>
public interface ISecretStore
{
    Task<string?> GetAsync(string key);
    Task SetAsync(string key, string value);
    void Remove(string key);
}
