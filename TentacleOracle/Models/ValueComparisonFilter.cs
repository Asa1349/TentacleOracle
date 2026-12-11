using TentacleOracle.Enums;

namespace TentacleOracle.Models;

public sealed class ValueComparisonFilter<T> where T : struct, IComparable<T>
{
    public FilterComparison Comparison { get; set; } = FilterComparison.Equal;

    public T? Value { get; set; }

    public bool IsActive => Value.HasValue;

    public void Clear() => Value = null;

    public ValueComparisonFilter<T> Clone() =>
        new()
        {
            Comparison = Comparison,
            Value = Value
        };
}