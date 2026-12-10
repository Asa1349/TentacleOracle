using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using TentacleOracle.Constants;
using TentacleOracle.Enums;
using TentacleOracle.Extensions;
using TentacleOracle.Models;

namespace TentacleOracle.Components.Dialog;

public partial class RecipeVersionDialog
{
    private bool _isPrinting;

    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;

    [Inject] private IJSRuntime JsRuntime { get; set; } = null!;

    [Inject] private IDialogService DialogService { get; set; } = null!;

    [Inject] private ILogger<RecipeVersionDialog> Logger { get; set; } = null!;

    [Parameter, EditorRequired] public string RecipeName { get; set; } = string.Empty;

    [Parameter] public string? DishName { get; set; }

    [Parameter, EditorRequired] public RecipeVersion Version { get; set; } = null!;

    private bool IsFullScreen => MudDialog.Options.FullScreen == true;

    private string FullScreenActionLabel => IsFullScreen ? "Exit full screen" : "Enter full screen";

    private Task ToggleFullScreenAsync() =>
        MudDialog.SetOptionsAsync(MudDialog.Options with { FullScreen = !IsFullScreen });

    private static string FormatDate(DateTime date) =>
        date.ToLocalTime().ToString(GlobalConstants.DefaultDateFormat, CultureInfo.CurrentCulture);

    private void Close() => MudDialog.Close();

    private async Task PrintToPdfAsync()
    {
        if (_isPrinting) return;

        _isPrinting = true;
        try
        {
            var parameters = new DialogParameters<RecipePrintOptionsDialog> { { dialog => dialog.Version, Version } };
            var dialog = await DialogService.ShowAsync<RecipePrintOptionsDialog>("Print options", parameters,
                new DialogOptions
                    { NoHeader = true, FullWidth = true, MaxWidth = MaxWidth.Large, CloseOnEscapeKey = true });
            if (await dialog.Result is not
                { Canceled: false, Data: RecipePrintOptionsDialog.Selection selection }) return;

            var printData = new
            {
                RecipeName = DishName ?? RecipeName,
                Version.Ingredients,
                Version.Instructions,
                selection.Servings,
                selection.CaloriesPerServing,
                selection.PreparationTimeMinutes,
                selection.FirstImageUrl,
                selection.AdditionalImageUrls,
                selection.IncludePageNumbers,
                selection.IncludePrintDate
            };

            await JsRuntime.InvokeVoidAsync("tentacleOracle.printRecipeVersion", printData);
        }
        catch (JSDisconnectedException)
        {
            // Expected if the user closes the dialog while JS is in flight.
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Could not open browser print dialog for recipe version {VersionName}.",
                Version.Name);
            await DialogService.ShowMessageAsync(MessageBoxType.Error,
                "The recipe print dialog could not be opened. Please try again.");
        }
        finally
        {
            _isPrinting = false;
        }
    }
}