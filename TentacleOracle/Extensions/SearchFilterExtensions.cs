namespace TentacleOracle.Extensions;

public static class SearchFilterExtensions
{
    private static IReadOnlyList<T> FilterBySearch<T>(this IReadOnlyList<T> items,
        string searchTerm,
        Func<T, string, bool> matchesSearch)
    {
        if (string.IsNullOrWhiteSpace(searchTerm)) return items;

        var term = searchTerm.Trim();
        return items.Where(item => matchesSearch(item, term)).ToList();
    }

    private static bool MatchesAnyField<T>(this T item,
        string term,
        params Func<T, string?>[] fieldSelectors)
    {
        foreach (var fieldSelector in fieldSelectors)
        {
            if (fieldSelector(item).ContainsSearchTerm(term)) return true;
        }

        return false;
    }

    private static bool ContainsSearchTerm(this string? value, string term) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Contains(term, StringComparison.CurrentCultureIgnoreCase);

    public static IReadOnlyList<T> FilterBySearch<T>(this IReadOnlyList<T> items,
        string searchTerm,
        params Func<T, string?>[] fieldSelectors)
    {
        if (fieldSelectors.Length == 0) return items;

        return items.FilterBySearch(searchTerm, (item, term) => item.MatchesAnyField(term, fieldSelectors));
    }
}