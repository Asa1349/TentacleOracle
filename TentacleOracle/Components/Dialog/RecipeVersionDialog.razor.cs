using Microsoft.AspNetCore.Components;
using MudBlazor;
using TentacleOracle.Models;

namespace TentacleOracle.Components.Dialog;

public partial class RecipeVersionDialog
{
    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;

    [Parameter, EditorRequired] public string RecipeName { get; set; } = string.Empty;

    [Parameter, EditorRequired] public RecipeVersion Version { get; set; } = null!;

    private void Close() => MudDialog.Close();
}