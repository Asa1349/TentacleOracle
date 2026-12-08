using System.ComponentModel.DataAnnotations;
using TentacleOracle.Constants;
using TentacleOracle.Enums;

namespace TentacleOracle.Models;

public class RecipeVersion
{
    public int Id { get; set; }

    [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;

    [Required, MaxLength(GlobalConstants.MaxRecipeIngredientsLength)]
    public string Ingredients { get; set; } = string.Empty;

    [Required, MaxLength(GlobalConstants.MaxRecipeInstructionsLength)]
    public string Instructions { get; set; } = string.Empty;

    public int? Servings { get; set; }

    public int? CaloriesPerServing { get; set; }

    public int? PreparationTimeMinutes { get; set; }

    public RecipeVersionType Type { get; set; }

    [MaxLength(2048)] public string? Url { get; set; }

    [MaxLength(64)] public string? PdfStorageKey { get; set; }

    [MaxLength(255)] public string? PdfFileName { get; set; }

    public long? PdfSizeBytes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime LastEditedAt { get; set; }

    public int RecipeId { get; set; }
    public Recipe Recipe { get; set; } = null!;

    public ICollection<RecipeVersionImage> Images { get; set; } = new List<RecipeVersionImage>();
}