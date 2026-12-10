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

    public static double? GetAverageStarRating(this Dish dish, int fieldCount = AppSettings.MaximumRatingFieldCount) =>
        ToStars(dish.GetAverageRating(fieldCount));

    public static double? GetAverageRating(this Dish dish, int fieldCount = AppSettings.MaximumRatingFieldCount)
    {
        ArgumentNullException.ThrowIfNull(dish);

        return dish.Ratings.Take(fieldCount)
            .Where(rating => rating != (int)DishRating.None)
            .Select(rating => (double?)rating)
            .Average();
    }
}