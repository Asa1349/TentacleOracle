namespace TentacleOracle.Interfaces;

public interface IRecipePdfStorage
{
    Task<string> StoreAsync(Stream content, CancellationToken cancellationToken = default);
    Task DeleteAsync(string? storageKey, CancellationToken cancellationToken = default);
    string? GetPath(string? storageKey);
}