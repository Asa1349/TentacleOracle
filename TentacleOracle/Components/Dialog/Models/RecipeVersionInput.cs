using TentacleOracle.Enums;
using TentacleOracle.Models;

namespace TentacleOracle.Components.Dialog.Models;

internal sealed class RecipeVersionInput
{
    public int Id { get; set; }
    public string Name { get; set; } = "Standard";
    public RecipeVersionType Type { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? LastEditedAt { get; set; }
    public string? Url { get; set; }
    public string? PdfStorageKey { get; set; }
    public string? PdfFileName { get; set; }
    public long? PdfSizeBytes { get; set; }
    public int? Servings { get; set; }
    public int? CaloriesPerServing { get; set; }
    public int? PreparationTimeMinutes { get; set; }
    public List<RecipeVersionImage> Images { get; set; } = [];
    public string Ingredients { get; set; } = string.Empty;
    public string Instructions { get; set; } = string.Empty;
}