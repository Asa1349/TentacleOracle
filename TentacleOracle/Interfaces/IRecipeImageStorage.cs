namespace TentacleOracle.Interfaces;

public interface IRecipeImageStorage
{
    Task<string> StoreAsync(string extension, Stream content, CancellationToken cancellationToken = default);
    Task DeleteAsync(string? storageKey, CancellationToken cancellationToken = default);
    string? GetPath(string? storageKey, string? extension);
}