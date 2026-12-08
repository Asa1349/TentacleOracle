using TentacleOracle.Enums;
using TentacleOracle.Models;

namespace TentacleOracle.Components.Dialog.Models;

internal sealed class RecipeVersionInput
{
    public int Id { get; init; }
    public string Name { get; set; } = "Standard";
    public RecipeVersionType Type { get; init; }
    public DateTime? CreatedAt { get; init; }
    public DateTime? LastEditedAt { get; init; }
    public string? Url { get; set; }
    public string? PdfStorageKey { get; init; }
    public string? PdfFileName { get; init; }
    public long? PdfSizeBytes { get; init; }
    public int? Servings { get; set; }
    public int? CaloriesPerServing { get; set; }
    public int? PreparationTimeMinutes { get; set; }
    public List<RecipeVersionImage> Images { get; init; } = [];
    public string Ingredients { get; set; } = string.Empty;
    public string Instructions { get; set; } = string.Empty;
}