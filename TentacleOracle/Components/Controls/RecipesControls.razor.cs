using Microsoft.AspNetCore.Components;
using MudBlazor;
using TentacleOracle.Components.Base;
using TentacleOracle.Components.Dialog;
using TentacleOracle.Enums;
using TentacleOracle.Extensions;
using TentacleOracle.Interfaces;
using TentacleOracle.Models;
using TentacleOracle.Services;

namespace TentacleOracle.Components.Controls;

public partial class RecipesControls : LifetimeComponentBase
{
    private static readonly DialogOptions RecipeDialogOptions = new()
    {
        NoHeader = true,
        FullWidth = true,
        MaxWidth = MaxWidth.Large,
        BackdropClick = false,
        CloseOnEscapeKey = false
    };

    private IDialogReference? _activeDialog;
    private bool _dialogOpen;
    private string? _error;

    [Inject] private IRecipeService RecipeService { get; set; } = null!;

    [Inject] private RecipeStateService RecipeStateService { get; set; } = null!;

    [Inject] private IDialogService DialogService { get; set; } = null!;

    [Inject] private ILogger<RecipesControls> Logger { get; set; } = null!;

    protected Recipe? SelectedRecipe => RecipeStateService.SelectedRecipe;

    protected bool IsBusy => IsDisposed || _dialogOpen;

    private Task AddRecipe() => ShowRecipeDialogAsync();

    private async Task EditSelectedRecipe()
    {
        if (SelectedRecipe is { } recipe) await ShowRecipeDialogAsync(recipe);
    }

    private async Task ShowRecipeDialogAsync(Recipe? recipeToEdit = null)
    {
        if (IsBusy) return;
        _dialogOpen = true;
        _error = null;
        Refresh();
        try
        {
            var parameters = new DialogParameters<RecipeDialog>
            {
                { dialog => dialog.RecipeToEdit, recipeToEdit }
            };
            var title = recipeToEdit == null ? "Add Recipe" : "Edit Recipe";
            var dialog = await DialogService.ShowAsync<RecipeDialog>(title, parameters, RecipeDialogOptions);
            if (IsDisposed)
            {
                dialog.Close();
                return;
            }

            _activeDialog = dialog;
            await dialog.Result.WaitAsync(LifetimeToken);
        }
        catch (OperationCanceledException) when (LifetimeToken.IsCancellationRequested)
        {
            // Expected when leaving the page.
        }
        catch (Exception exception)
        {
            if (IsDisposed) return;
            Logger.LogError(exception, "Could not open the recipe dialog.");
            _error = "The recipe dialog could not be opened. Please reload the page.";
        }
        finally
        {
            if (!IsDisposed)
            {
                _activeDialog = null;
                _dialogOpen = false;
                Refresh();
            }
        }
    }

    private async Task DeleteSelectedRecipe()
    {
        if (IsBusy || SelectedRecipe is not { } recipe) return;
        _dialogOpen = true;
        _error = null;
        Refresh();
        try
        {
            var confirmed = await DialogService.ShowMessageAsync(MessageBoxType.Warning,
                $"Are you sure you want to remove the recipe '{recipe.Name}'?", MessageBoxButtons.YesNo,
                LifetimeToken);
            if (IsDisposed || confirmed != true) return;

            await RecipeService.DeleteRecipeAsync(recipe.Id, LifetimeToken);
            if (IsDisposed) return;
            RecipeStateService.SelectRecipe(null);
            await RecipeStateService.NotifyRecipesChangedAsync();
        }
        catch (OperationCanceledException) when (LifetimeToken.IsCancellationRequested)
        {
            // Expected when leaving the page.
        }
        catch (Exception exception)
        {
            if (IsDisposed) return;
            Logger.LogError(exception, "Could not delete recipe {RecipeId}.", recipe.Id);
            _error = $"The recipe '{recipe.Name}' could not be deleted. Please reload the page.";
        }
        finally
        {
            if (!IsDisposed)
            {
                _dialogOpen = false;
                Refresh();
            }
        }
    }

    protected override void OnInitialized()
    {
        RecipeStateService.OnChange += Refresh;
    }

    public override void Dispose()
    {
        if (IsDisposed) return;
        RecipeStateService.OnChange -= Refresh;
        base.Dispose();
        _activeDialog?.Close();
    }
}