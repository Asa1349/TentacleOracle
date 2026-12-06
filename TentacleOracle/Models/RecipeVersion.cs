using System.ComponentModel.DataAnnotations;

namespace TentacleOracle.Models;

public class RecipeVersion
{
    public int Id { get; set; }

    [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;

    [Required] public string Ingredients { get; set; } = string.Empty;

    [Required] public string Instructions { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime LastEditedAt { get; set; }

    public int RecipeId { get; set; }
    public Recipe Recipe { get; set; } = null!;
}