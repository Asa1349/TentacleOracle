using Microsoft.AspNetCore.Components;
using MudBlazor;
using TentacleOracle.Enums;

namespace TentacleOracle.Components.Dialog;

public partial class MessageBoxDialog : ComponentBase
{
    public const string SecondaryActionResult = "secondary-action";

    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;

    [Parameter] [EditorRequired] public MessageBoxType Type { get; set; }

    [Parameter] [EditorRequired] public string Text { get; set; } = string.Empty;

    [Parameter] public MessageBoxButtons Buttons { get; set; } = MessageBoxButtons.Ok;

    [Parameter] public bool ConfirmDisabled { get; set; }

    [Parameter] public string? SecondaryLinkText { get; set; }

    private string Title => Type.ToString();

    private void Confirm()
    {
        MudDialog.Close(DialogResult.Ok(true));
    }

    private void Decline()
    {
        MudDialog.Close(DialogResult.Ok(false));
    }

    private void Cancel()
    {
        MudDialog.Cancel();
    }

    private void SecondaryAction()
    {
        MudDialog.Close(DialogResult.Ok(SecondaryActionResult));
    }
}