using TentacleOracle.Models;

namespace TentacleOracle.Extensions;

internal static class RecipeImageExtensions
{
    public static string GetRecipeImageUrl(this RecipeVersionImage image) =>
        $"/recipe-images/{Uri.EscapeDataString(image.StorageKey)}/{Uri.EscapeDataString(image.Extension)}";
}