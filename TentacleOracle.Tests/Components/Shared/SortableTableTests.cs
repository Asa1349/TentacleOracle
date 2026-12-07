using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using TentacleOracle.Components.Shared;
using TestContext = Bunit.TestContext;

namespace TentacleOracle.Tests.Components.Shared;

[TestFixture]
public sealed class SortableTableTests
{
    private static readonly IReadOnlyList<SortableColumnDefinition<TestRow>> Columns =
    [
        new() { HeaderText = "Name", SortKeySelector = row => row.Name },
        new() { HeaderText = "Calories", SortKeySelector = row => row.Calories }
    ];

    [Test]
    public void Render_NullItems_ShowsLoadingRow()
    {
        using var context = CreateContext();

        var cut = context.RenderComponent<SortableTable<TestRow>>(parameters => parameters
            .Add(component => component.Columns, Columns)
            .Add(component => component.RowTemplate, RowTemplate));

        Assert.That(cut.Markup, Does.Contain("Loading..."));
    }

    [Test]
    public void Render_EmptyItems_ShowsEmptyState()
    {
        using var context = CreateContext();

        var cut = context.RenderComponent<SortableTable<TestRow>>(parameters => parameters
            .Add(component => component.Columns, Columns)
            .Add(component => component.RowTemplate, RowTemplate)
            .Add(component => component.Items, Array.Empty<TestRow>()));

        Assert.That(cut.Markup, Does.Contain("No entries were found!"));
    }

    [Test]
    public async Task Render_Items_ClickingHeaderTogglesSortOrder()
    {
        using var context = CreateContext();
        var items = new[]
        {
            new TestRow("B dish", 300),
            new TestRow("A dish", 200)
        };

        var cut = context.RenderComponent<SortableTable<TestRow>>(parameters => parameters
            .Add(component => component.Columns, Columns)
            .Add(component => component.RowTemplate, RowTemplate)
            .Add(component => component.Items, items));

        var rowsBeforeClick = cut.FindAll("tbody tr");
        Assert.That(rowsBeforeClick[0].TextContent, Does.Contain("A dish"));

        await cut.Find("thead th").ClickAsync(new MouseEventArgs());

        var rowsAfterClick = cut.FindAll("tbody tr");
        Assert.That(rowsAfterClick[0].TextContent, Does.Contain("B dish"));
    }

    [Test]
    public async Task Render_Items_RowClickInvokesCallback()
    {
        using var context = CreateContext();
        var clickedName = string.Empty;
        var items = new[]
        {
            new TestRow("A dish", 200)
        };

        var cut = context.RenderComponent<SortableTable<TestRow>>(parameters => parameters
            .Add(component => component.Columns, Columns)
            .Add(component => component.RowTemplate, RowTemplate)
            .Add(component => component.Items, items)
            .Add(component => component.RowClicked,
                EventCallback.Factory.Create<TestRow>(this, row => clickedName = row.Name)));

        await cut.Find("tbody tr").ClickAsync(new MouseEventArgs());
        Assert.That(clickedName, Is.EqualTo("A dish"));
    }

    private static RenderFragment<TestRow> RowTemplate => row => builder =>
    {
        builder.OpenElement(0, "td");
        builder.AddContent(1, row.Name);
        builder.CloseElement();

        builder.OpenElement(2, "td");
        builder.AddContent(3, row.Calories);
        builder.CloseElement();
    };

    private static TestContext CreateContext()
    {
        return new TestContext();
    }

    private sealed record TestRow(string Name, int Calories);
}