using Microsoft.AspNetCore.Components;

namespace TentacleOracle.Components.Shared;

public partial class SortableTable<TItem> : ComponentBase
{
    private bool _sortAscending = true;
    private int _sortColumnIndex;

    [Parameter, EditorRequired] public IReadOnlyList<SortableColumnDefinition<TItem>> Columns { get; set; } = [];
    [Parameter, EditorRequired] public RenderFragment<TItem> RowTemplate { get; set; } = null!;
    [Parameter] public IReadOnlyList<TItem>? Items { get; set; }
    [Parameter] public bool HasError { get; set; }
    [Parameter] public RenderFragment? ErrorContent { get; set; }
    [Parameter] public RenderFragment? LoadingContent { get; set; }
    [Parameter] public RenderFragment? EmptyContent { get; set; }
    [Parameter] public Func<TItem, string?> RowClassSelector { get; set; } = _ => null;
    [Parameter] public EventCallback<TItem> RowClicked { get; set; }

    protected override void OnParametersSet()
    {
        if (Columns.Count == 0)
        {
            throw new InvalidOperationException("SortableTable requires at least one column.");
        }

        if (_sortColumnIndex >= Columns.Count)
        {
            _sortColumnIndex = 0;
            _sortAscending = true;
        }

        LoadingContent ??= builder => builder.AddContent(0, "Loading...");
        EmptyContent ??= builder => builder.AddContent(0, "No entries were found!");
        ErrorContent ??= builder => builder.AddContent(0, "An error occurred.");
    }

    private IEnumerable<TItem> GetSortedItems()
    {
        var column = Columns[_sortColumnIndex];
        var comparer = ComparableKeyComparer.Instance;

        return _sortAscending
            ? Items!.OrderBy(item => column.SortKeySelector(item), comparer)
            : Items!.OrderByDescending(item => column.SortKeySelector(item), comparer);
    }

    private async Task OnRowClickAsync(TItem item)
    {
        if (RowClicked.HasDelegate)
        {
            await RowClicked.InvokeAsync(item);
        }
    }

    private void SortBy(int columnIndex)
    {
        if (_sortColumnIndex == columnIndex)
        {
            _sortAscending = !_sortAscending;
        }
        else
        {
            _sortColumnIndex = columnIndex;
            _sortAscending = true;
        }
    }

    private string GetSortDirection(int columnIndex)
    {
        if (_sortColumnIndex != columnIndex) return "none";
        return _sortAscending ? "ascending" : "descending";
    }

    private sealed class ComparableKeyComparer : IComparer<IComparable?>
    {
        public static ComparableKeyComparer Instance { get; } = new();

        public int Compare(IComparable? x, IComparable? y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x is null) return -1;
            if (y is null) return 1;

            if (x is string leftString && y is string rightString)
            {
                return StringComparer.CurrentCultureIgnoreCase.Compare(leftString, rightString);
            }

            return x.CompareTo(y);
        }
    }
}