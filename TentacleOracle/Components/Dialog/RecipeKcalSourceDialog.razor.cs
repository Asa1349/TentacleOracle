using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace TentacleOracle.Components.Dialog;

public partial class RecipeKcalSourceDialog : ComponentBase
{
    private int? _selectedIndex;

    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;

    [Parameter] public IReadOnlyList<RecipeKcalOption> Options { get; set; } = [];

    private void Confirm()
    {
        if (_selectedIndex is not { } index || index < 0 || index >= Options.Count)
        {
            return;
        }

        MudDialog.Close(DialogResult.Ok(Options[index]));
    }

    private void Cancel()
    {
        MudDialog.Cancel();
    }
}