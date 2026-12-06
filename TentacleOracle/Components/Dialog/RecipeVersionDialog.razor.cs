using System.Globalization;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using TentacleOracle.Constants;
using TentacleOracle.Models;

namespace TentacleOracle.Components.Dialog;

public partial class RecipeVersionDialog
{
    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;

    [Parameter, EditorRequired] public string RecipeName { get; set; } = string.Empty;

    [Parameter] public string? DishName { get; set; }

    [Parameter, EditorRequired] public RecipeVersion Version { get; set; } = null!;

    private static string FormatDate(DateTime date) =>
        date.ToLocalTime().ToString(GlobalConstants.DefaultDateFormat, CultureInfo.CurrentCulture);

    private void Close() => MudDialog.Close();
}