using System.ComponentModel.DataAnnotations;

namespace TentacleOracle.Models;

public class RecipeVersionImage
{
    public int Id { get; init; }

    [Required, MaxLength(64)] public string StorageKey { get; init; } = string.Empty;

    [Required, MaxLength(255)] public string FileName { get; init; } = string.Empty;

    [Required, MaxLength(10)] public string Extension { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    public int RecipeVersionId { get; init; }
    public RecipeVersion RecipeVersion { get; init; } = null!;
}