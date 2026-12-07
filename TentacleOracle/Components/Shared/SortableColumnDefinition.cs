namespace TentacleOracle.Components.Shared;

public sealed class SortableColumnDefinition<TItem>
{
    public required string HeaderText { get; init; }
    public required Func<TItem, IComparable?> SortKeySelector { get; init; }
}