using TentacleOracle.Enums;
using TentacleOracle.Models;

namespace TentacleOracle.Tests.TestData;

internal static class DishFactory
{
    public static Dish Create(int id = 1, string? name = null, int[]? ratings = null,
        DishNutritionTag[]? nutritionTags = null) => new()
    {
        Id = id,
        Name = name ?? $"Dish {id}",
        Category = "Test category",
        Kcal = 400,
        Ratings = ratings ?? [],
        NutritionTags = nutritionTags ?? []
    };

    public static List<Dish> CreateMany(int count) => Enumerable.Range(1, count).Select(id => Create(id)).ToList();
}