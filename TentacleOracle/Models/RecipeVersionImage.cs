using System.ComponentModel.DataAnnotations;

namespace TentacleOracle.Models;

public class RecipeVersionImage
{
    public int Id { get; set; }

    [Required, MaxLength(64)] public string StorageKey { get; set; } = string.Empty;

    [Required, MaxLength(255)] public string FileName { get; set; } = string.Empty;

    [Required, MaxLength(10)] public string Extension { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public int RecipeVersionId { get; set; }
    public RecipeVersion RecipeVersion { get; set; } = null!;
}