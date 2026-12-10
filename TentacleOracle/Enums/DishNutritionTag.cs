using System.ComponentModel.DataAnnotations;

namespace TentacleOracle.Enums;

public enum DishNutritionTag
{
    [Display(Name = "Low Carb")] LowCarb = 1,
    [Display(Name = "High Protein")] HighProtein = 2,
    [Display(Name = "Low Fat")] LowFat = 3,
    [Display(Name = "High Fibre")] HighFibre = 4,
    [Display(Name = "Low Sugar")] LowSugar = 5
}