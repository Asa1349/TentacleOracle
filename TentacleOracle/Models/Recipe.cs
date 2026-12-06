using System.ComponentModel.DataAnnotations;

namespace TentacleOracle.Models;

public class Recipe
{
    public int Id { get; set; }

    [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;

    public int? DishId { get; set; }
    public Dish? Dish { get; set; }

    public ICollection<RecipeVersion> Versions { get; set; } = new List<RecipeVersion>();
}