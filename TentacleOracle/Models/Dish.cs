using System.ComponentModel.DataAnnotations;
using TentacleOracle.Enums;

namespace TentacleOracle.Models;

public class Dish
{
    public int Id { get; init; }

    [MaxLength(100)] public string Name { get; init; } = string.Empty;

    [MaxLength(100)] public string Category { get; init; } = string.Empty;

    public int Kcal { get; init; }
    public int Effort { get; init; }
    public int? HealthRating { get; init; }
    public int[] Ratings { get; init; } = [];
    public DishNutritionTag[] NutritionTags { get; init; } = [];
    public DietType[] DietType { get; init; } = [];
}