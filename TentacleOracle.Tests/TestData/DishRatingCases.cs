using TentacleOracle.Enums;

namespace TentacleOracle.Tests.TestData;

public static class DishRatingCases
{
    public static IEnumerable<TestCaseData> StarRatings =>
    [
        new(DishRating.None, null),
        new(DishRating.VeryTasty, 5d),
        new(DishRating.Tasty, 4d),
        new(DishRating.Okay, 3d),
        new(DishRating.SoSo, 2d),
        new(DishRating.NotGood, 1d)
    ];

    public static IEnumerable<TestCaseData> AverageRatings =>
    [
        new(0, 0, null),
        new(2, 0, 2d),
        new(0, 3, 3d),
        new(2, 3, 2.5d),
        new(3, 2, 2.5d),
        new(1, 1, 1d),
        new(5, 5, 5d),
        new(1, 5, 3d)
    ];

    public static IEnumerable<TestCaseData> StarIcons =>
    [
        new(0, 0, 0, 0, 0),
        new(1, 0, 5, 0, 0),
        new(2, 3, 3, 1, 1),
        new(5, 5, 1, 0, 4)
    ];

    public static IEnumerable<TestCaseData> HealthRatingRingAngles =>
    [
        new(0, 0),
        new(25, 90),
        new(50, 180),
        new(75, 270),
        new(100, 360)
    ];

    public static IEnumerable<TestCaseData> EnabledFieldAverages =>
    [
        new(new[] { 5, 1, 1, 5 }, new[] { true, false, true, false }, 3d),
        new(new[] { 5, 1, 1, 5 }, new[] { false, true, false, true }, 3d),
        new(new[] { 5, 1, 1, 5 }, new[] { true, false, false, false }, 5d)
    ];
}