using System.ComponentModel.DataAnnotations;

namespace TentacleOracle.Enums;

public enum DishRating
{
    [Display(Name = "None")] None = 0,
    [Display(Name = "Very Tasty")] VeryTasty = 1,
    [Display(Name = "Tasty")] Tasty = 2,
    [Display(Name = "Okay")] Okay = 3,
    [Display(Name = "So-so")] SoSo = 4,
    [Display(Name = "Not Good")] NotGood = 5
}