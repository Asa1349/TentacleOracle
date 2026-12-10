using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using TentacleOracle.Components.Dialog;
using TentacleOracle.Models;
using TestContext = Bunit.TestContext;

namespace TentacleOracle.Tests.Components.Dialog;

[TestFixture]
public sealed class RecipeVersionDialogTests
{
    [Test]
    public async Task FullScreenToggle_RestoresDialogSizeAndKeepsVersionOpen()
    {
        using var context = new TestContext();
        context.Services.AddMudServices();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = context.RenderComponent<MudDialogProvider>();
        var dialogs = context.Services.GetRequiredService<IDialogService>();
        await cut.InvokeAsync(() => dialogs.ShowAsync<RecipeVersionDialog>("Recipe",
            new DialogParameters<RecipeVersionDialog>
            {
                { dialog => dialog.RecipeName, "Soup" },
                { dialog => dialog.Version, new RecipeVersion { Instructions = "Stir." } }
            },
            new DialogOptions { NoHeader = true, FullWidth = true, MaxWidth = MaxWidth.Large }));

        await cut.Find("button[aria-label='Enter full screen']").ClickAsync(new MouseEventArgs());
        Assert.That(cut.FindAll(".mud-dialog-fullscreen .recipe-version-dialog--fullscreen"), Has.Count.EqualTo(1));
        Assert.That(cut.Find(".recipe-version-content").TextContent, Does.Contain("Stir."));

        await cut.Find("button[aria-label='Exit full screen']").ClickAsync(new MouseEventArgs());
        Assert.That(cut.FindAll(".mud-dialog-fullscreen"), Is.Empty);
        Assert.That(cut.Find("#recipe-version-title").TextContent, Is.EqualTo("Soup"));
        Assert.That(cut.Find(".recipe-version-print-trigger").HasAttribute("disabled"), Is.False);
    }
}