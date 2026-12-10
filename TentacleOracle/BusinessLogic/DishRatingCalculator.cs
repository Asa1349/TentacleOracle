using TentacleOracle.Enums;
using TentacleOracle.Models;

namespace TentacleOracle.BusinessLogic;

public static class DishRatingCalculator
{
    public const int MaxRatingStars = (int)DishRating.NotGood;

    // The stored scale starts at 1 for the best rating; the star scale runs in the opposite direction.
    private static double? ToStars(double? rating) => MaxRatingStars + (int)DishRating.VeryTasty - rating;

    public static double? GetStarRating(this DishRating rating) =>
        ToStars(rating == DishRating.None ? null : (int)rating);

    public static double? GetAverageStarRating(this Dish dish, IReadOnlyList<bool>? enabledFields = null) =>
        ToStars(dish.GetAverageRating(enabledFields));

    public static double? GetAverageRating(this Dish dish, IReadOnlyList<bool>? enabledFields = null)
    {
        ArgumentNullException.ThrowIfNull(dish);

        return dish.Ratings
            .Select((rating, index) => (rating, index))
            .Where(item => (enabledFields is null || item.index < enabledFields.Count && enabledFields[item.index]) &&
                           item.rating != (int)DishRating.None)
            .Select(item => (double?)item.rating)
            .Average();
    }
}