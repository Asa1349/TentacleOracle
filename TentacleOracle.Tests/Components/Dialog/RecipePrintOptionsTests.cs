using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using MudBlazor;
using MudBlazor.Services;
using TentacleOracle.Components.Dialog;
using TentacleOracle.Models;
using TestContext = Bunit.TestContext;

namespace TentacleOracle.Tests.Components.Dialog;

[TestFixture]
public sealed class RecipePrintOptionsTests
{
    private const string PrintFunction = "tentacleOracle.printRecipeVersion";

    [TestCase(true)]
    [TestCase(false)]
    public async Task Print_OnlyInvokesBrowserWithConfirmedSelection(bool includePageNumbers)
    {
        using var context = new TestContext();
        context.Services.AddMudServices();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = context.RenderComponent<MudDialogProvider>();
        var dialogs = context.Services.GetRequiredService<IDialogService>();
        var version = new RecipeVersion
        {
            Servings = 4,
            CaloriesPerServing = 350,
            PreparationTimeMinutes = 25,
            Images =
            [
                new RecipeVersionImage { StorageKey = "first", Extension = "png", FileName = "First.png" },
                new RecipeVersionImage { StorageKey = "second", Extension = "jpg", FileName = "Second.jpg" },
                new RecipeVersionImage { StorageKey = "third", Extension = "webp", FileName = "Third.webp" }
            ]
        };
        await cut.InvokeAsync(() => dialogs.ShowAsync<RecipeVersionDialog>("Recipe",
            new DialogParameters<RecipeVersionDialog>
            {
                { dialog => dialog.RecipeName, "Soup" },
                { dialog => dialog.Version, version }
            }));

        var clickPrint = cut.Find(".recipe-version-print-trigger").ClickAsync(new MouseEventArgs());
        cut.WaitForElement(".print-options");
        Assert.That(cut.FindAll(".print-options input.form-checkbox"),
            Has.Count.EqualTo(cut.FindAll(".print-options input[type='checkbox']").Count));
        Assert.That(context.JSInterop.Invocations[PrintFunction], Is.Empty);
        await cut.Find(".print-options-actions button:last-child").ClickAsync(new MouseEventArgs());
        await clickPrint;
        Assert.That(context.JSInterop.Invocations[PrintFunction], Is.Empty);

        clickPrint = cut.Find(".recipe-version-print-trigger").ClickAsync(new MouseEventArgs());
        cut.WaitForElement(".print-options");
        cut.FindAll(".print-option-group input")[0].Change(false);
        cut.Find(".print-cover-option select").Change("1");
        Assert.That(cut.FindAll(".print-picture input")[1].HasAttribute("disabled"), Is.True);
        cut.FindAll(".print-picture input")[2].Change(false);
        const string footerOptions = ".print-option-group:last-of-type input";
        Assert.That(cut.FindAll(footerOptions)[1].HasAttribute("checked"), Is.True);
        cut.FindAll(footerOptions)[0].Change(true);
        if (!includePageNumbers)
            cut.FindAll(footerOptions)[1].Change(false);
        await cut.Find(".print-options-actions button:first-child").ClickAsync(new MouseEventArgs());
        await clickPrint;

        var invocation = context.JSInterop.Invocations[PrintFunction].Single();
        var data = JsonSerializer.SerializeToElement(invocation.Arguments.Single());
        using (Assert.EnterMultipleScope())
        {
            Assert.That(data.GetProperty("Servings").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(data.GetProperty("CaloriesPerServing").GetInt32(), Is.EqualTo(350));
            Assert.That(data.GetProperty("PreparationTimeMinutes").GetInt32(), Is.EqualTo(25));
            Assert.That(data.GetProperty("FirstImageUrl").GetString(), Is.EqualTo("/recipe-images/second/jpg"));
            Assert.That(data.GetProperty("AdditionalImageUrls").EnumerateArray().Select(url => url.GetString()),
                Is.EqualTo(new[] { "/recipe-images/first/png" }));
            Assert.That(data.GetProperty("IncludePrintDate").GetBoolean(), Is.True);
            Assert.That(data.TryGetProperty("PrintedAt", out _), Is.False);
            Assert.That(data.GetProperty("IncludePageNumbers").GetBoolean(), Is.EqualTo(includePageNumbers));
        }
    }

    [Test]
    public async Task Print_WhenBrowserThrows_ShowsErrorAndEnablesPrintAgain()
    {
        using var context = new TestContext();
        context.Services.AddMudServices();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.JSInterop.SetupVoid(PrintFunction, _ => true).SetException(new JSException("Printer unavailable"));
        var cut = context.RenderComponent<MudDialogProvider>();
        var dialogs = context.Services.GetRequiredService<IDialogService>();
        await cut.InvokeAsync(() => dialogs.ShowAsync<RecipeVersionDialog>("Recipe",
            new DialogParameters<RecipeVersionDialog>
            {
                { dialog => dialog.RecipeName, "Soup" },
                { dialog => dialog.Version, new RecipeVersion() }
            }));

        var clickPrint = cut.Find(".recipe-version-print-trigger").ClickAsync(new MouseEventArgs());
        var confirmPrint = cut.WaitForElement(".print-options-actions button:first-child")
            .ClickAsync(new MouseEventArgs());
        Assert.That(cut.WaitForElement("#message-box-title").TextContent, Is.EqualTo("Error"));
        Assert.That(cut.Find("#message-box-text").TextContent, Does.Contain("Please try again."));

        await cut.Find(".message-box .dialog-actions button").ClickAsync(new MouseEventArgs());
        await Task.WhenAll(clickPrint, confirmPrint);
        Assert.That(cut.Find(".recipe-version-print-trigger").HasAttribute("disabled"), Is.False);
    }
}