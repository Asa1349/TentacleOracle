using TentacleOracle.Interfaces;

namespace TentacleOracle.Services;

public sealed class LocalRecipePdfStorage(IConfiguration configuration, IWebHostEnvironment environment)
    : IRecipePdfStorage
{
    public const long MaxFileSizeBytes = 20 * 1024 * 1024;

    private readonly string _directory = ResolveDirectory(configuration, environment);

    public async Task<string> StoreAsync(Stream content, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_directory);
        var storageKey = Guid.NewGuid().ToString("N");
        var path = Path.Combine(_directory, $"{storageKey}.pdf");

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
                if (totalBytes > MaxFileSizeBytes) throw new InvalidDataException("PDF exceeds the upload limit.");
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
        var path = GetPath(storageKey);
        if (path != null && File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    public string? GetPath(string? storageKey)
    {
        if (!Guid.TryParseExact(storageKey, "N", out var key)) return null;
        return Path.Combine(_directory, $"{key:N}.pdf");
    }

    private static string ResolveDirectory(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configuredPath = configuration["Storage:RecipePdfPath"];
        if (!string.IsNullOrWhiteSpace(configuredPath) && Path.IsPathRooted(configuredPath))
            return Path.GetFullPath(configuredPath);

        if (string.Equals(environment.EnvironmentName, "Development", StringComparison.OrdinalIgnoreCase))
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TentacleOracle", "development", "recipe-pdfs");

        if (!string.IsNullOrWhiteSpace(configuredPath))
            return Path.GetFullPath(Path.Combine(environment.ContentRootPath, configuredPath));

        return Path.GetFullPath(Path.Combine(environment.ContentRootPath, "storage", "recipe-pdfs"));
    }
}