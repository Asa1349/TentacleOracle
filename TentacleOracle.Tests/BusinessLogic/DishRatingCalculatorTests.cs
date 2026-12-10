using TentacleOracle.BusinessLogic;
using TentacleOracle.Enums;
using TentacleOracle.Tests.TestData;

namespace TentacleOracle.Tests.BusinessLogic;

[TestFixture]
public sealed class DishRatingCalculatorTests
{
    [TestCaseSource(typeof(DishRatingCases), nameof(DishRatingCases.StarRatings))]
    public void GetStarRating_MapsStoredRating(DishRating rating, double? expected) =>
        Assert.That(rating.GetStarRating(), Is.EqualTo(expected));

    [TestCaseSource(typeof(DishRatingCases), nameof(DishRatingCases.AverageRatings))]
    public void GetAverageRating_IgnoresUnratedValues(int ratingA, int ratingB, double? expected)
    {
        var dish = DishFactory.Create(ratings: [ratingA, ratingB]);

        Assert.That(dish.GetAverageRating(), Is.EqualTo(expected));
    }

    [TestCaseSource(typeof(DishRatingCases), nameof(DishRatingCases.EnabledFieldAverages))]
    public void GetAverageRating_UsesEnabledRatingFieldSlots(int[] ratings, bool[] enabledFields, double expected)
    {
        var dish = DishFactory.Create(ratings: ratings);

        Assert.That(dish.GetAverageRating(enabledFields), Is.EqualTo(expected));
    }

    [Test]
    public void GetAverageRating_NullDish_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => DishRatingCalculator.GetAverageRating(null!));
    }
}