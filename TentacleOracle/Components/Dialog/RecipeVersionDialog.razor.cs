using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using TentacleOracle.Constants;
using TentacleOracle.Models;

namespace TentacleOracle.Components.Dialog;

public partial class RecipeVersionDialog
{
    private bool _isPrinting;

    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;

    [Inject] private IJSRuntime JsRuntime { get; set; } = null!;

    [Inject] private ILogger<RecipeVersionDialog> Logger { get; set; } = null!;

    [Parameter, EditorRequired] public string RecipeName { get; set; } = string.Empty;

    [Parameter] public string? DishName { get; set; }

    [Parameter, EditorRequired] public RecipeVersion Version { get; set; } = null!;

    private static string FormatDate(DateTime date) =>
        date.ToLocalTime().ToString(GlobalConstants.DefaultDateFormat, CultureInfo.CurrentCulture);

    private void Close() => MudDialog.Close();

    private async Task PrintToPdfAsync()
    {
        if (_isPrinting) return;

        _isPrinting = true;
        try
        {
            var printedAt =
                DateTime.Now.ToString(GlobalConstants.PrintFooterDateTimeFormat, CultureInfo.CurrentCulture);
            var recipeDisplayName = DishName ?? RecipeName;
            await JsRuntime.InvokeVoidAsync("tentacleOracle.printRecipeVersion", printedAt, recipeDisplayName);
        }
        catch (JSDisconnectedException)
        {
            // Expected if the user closes the dialog while JS is in flight.
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Could not open browser print dialog for recipe version {VersionName}.",
                Version.Name);
        }
        finally
        {
            _isPrinting = false;
        }
    }
}