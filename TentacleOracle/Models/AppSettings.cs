using System.ComponentModel.DataAnnotations;

namespace TentacleOracle.Models;

public class AppSettings : IValidatableObject
{
    public const int MinimumMealCount = 1;
    public const int MaximumMealCount = 28;
    public const int DefaultMealCount = 7;
    public const int MaximumRatingFieldCount = 4;
    public const int RatingNameMaxLength = 25;

    public int Id { get; init; } = 1;

    [Range(MinimumMealCount, MaximumMealCount, ErrorMessage = "Please enter a whole number between {1} and {2}.")]
    public int MealCount { get; set; } = DefaultMealCount;

    public List<string?> RatingNames { get; set; } = ["Rating A", "Rating B", "Rating C", "Rating D"];
    public List<bool> RatingFieldEnabled { get; set; } = [true, true, false, false];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (RatingNames.Count != MaximumRatingFieldCount)
        {
            yield return new ValidationResult($"Please provide exactly {MaximumRatingFieldCount} rating names.",
                [nameof(RatingNames)]);
            yield break;
        }

        if (RatingFieldEnabled.Count != MaximumRatingFieldCount || !RatingFieldEnabled.Any(enabled => enabled))
        {
            yield return new ValidationResult("Enable at least one rating field.", [nameof(RatingFieldEnabled)]);
            yield break;
        }

        for (var index = 0; index < MaximumRatingFieldCount; index++)
        {
            if (!RatingFieldEnabled[index]) continue;

            var name = RatingNames[index];
            if (string.IsNullOrWhiteSpace(name) || name.Length > RatingNameMaxLength)
                yield return new ValidationResult(
                    $"Field {index + 1} name must contain 1 to {RatingNameMaxLength} characters.",
                    [nameof(RatingNames)]);
        }
    }
}