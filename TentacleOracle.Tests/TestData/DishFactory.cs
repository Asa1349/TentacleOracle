using TentacleOracle.Models;

namespace TentacleOracle.Tests.TestData;

internal static class DishFactory
{
    public static Dish Create(int id = 1, string? name = null, params int[] ratings) => new()
    {
        Id = id,
        Name = name ?? $"Dish {id}",
        Category = "Test category",
        Kcal = 400,
        Ratings = ratings
    };

    public static List<Dish> CreateMany(int count) => Enumerable.Range(1, count).Select(id => Create(id)).ToList();
}