using TentacleOracle.Interfaces;

namespace TentacleOracle.Services;

public sealed class LocalRecipeImageStorage(IConfiguration configuration, IWebHostEnvironment environment)
    : IRecipeImageStorage
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024;
    public const int MaxImagesPerVersion = 10;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly string _directory = ResolveDirectory(configuration, environment);

    public async Task<string> StoreAsync(string extension, Stream content,
        CancellationToken cancellationToken = default)
    {
        if (!AllowedExtensions.Contains(extension)) throw new InvalidDataException("Unsupported image format.");

        Directory.CreateDirectory(_directory);
        var storageKey = Guid.NewGuid().ToString("N");
        var path = Path.Combine(_directory, $"{storageKey}{extension.ToLowerInvariant()}");
        try
        {
            await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
            var buffer = new byte[81920];
            long totalBytes = 0;
            int bytesRead;
            while ((bytesRead = await content.ReadAsync(buffer, cancellationToken)) > 0)
            {
                totalBytes += bytesRead;
                if (totalBytes > MaxFileSizeBytes) throw new InvalidDataException("Image exceeds the upload limit.");
                await target.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
            }

            return storageKey;
        }
        catch
        {
            if (File.Exists(path)) File.Delete(path);
            throw;
        }
    }

    public Task DeleteAsync(string? storageKey, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        foreach (var extension in AllowedExtensions)
        {
            var path = GetPath(storageKey, extension);
            if (path != null && File.Exists(path)) File.Delete(path);
        }

        return Task.CompletedTask;
    }

    public string? GetPath(string? storageKey, string? extension)
    {
        if (!Guid.TryParseExact(storageKey, "N", out var key)
            || extension == null
            || !AllowedExtensions.Contains(extension)) return null;
        return Path.Combine(_directory, $"{key:N}{extension.ToLowerInvariant()}");
    }

    private static string ResolveDirectory(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configuredPath = configuration["Storage:RecipeImagePath"];
        if (!string.IsNullOrWhiteSpace(configuredPath) && Path.IsPathRooted(configuredPath))
            return Path.GetFullPath(configuredPath);

        if (string.Equals(environment.EnvironmentName, "Development", StringComparison.OrdinalIgnoreCase))
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TentacleOracle", "development", "recipe-images");

        if (!string.IsNullOrWhiteSpace(configuredPath))
            return Path.GetFullPath(Path.Combine(environment.ContentRootPath, configuredPath));

        return Path.GetFullPath(Path.Combine(environment.ContentRootPath, "storage", "recipe-images"));
    }
}