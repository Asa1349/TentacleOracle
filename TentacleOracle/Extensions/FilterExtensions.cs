using TentacleOracle.Enums;
using TentacleOracle.Models;

namespace TentacleOracle.Extensions;

public static class FilterExtensions
{
    public static IReadOnlyList<T> ApplyPredicates<T>(this IEnumerable<T> items, params Func<T, bool>[] predicates)
    {
        if (predicates.Length == 0) return items.ToList();

        return items.Where(item => predicates.All(predicate => predicate(item))).ToList();
    }

    public static bool MatchesFilter<T>(this T value, ValueComparisonFilter<T> filter)
        where T : struct, IComparable<T>
    {
        if (!filter.IsActive || filter.Value is not { } target) return true;

        return filter.Comparison switch
        {
            FilterComparison.Equal => value.CompareTo(target) == 0,
            FilterComparison.GreaterThan => value.CompareTo(target) > 0,
            FilterComparison.GreaterThanOrEqual => value.CompareTo(target) >= 0,
            FilterComparison.LessThan => value.CompareTo(target) < 0,
            FilterComparison.LessThanOrEqual => value.CompareTo(target) <= 0,
            _ => throw new InvalidOperationException($"Unsupported comparison operator: {filter.Comparison}.")
        };
    }

    public static bool MatchesFilter<T>(this T? value, ValueComparisonFilter<T> filter)
        where T : struct, IComparable<T> =>
        !filter.IsActive || (value is { } existing && existing.MatchesFilter(filter));
}