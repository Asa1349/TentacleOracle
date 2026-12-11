using Microsoft.AspNetCore.Components;
using MudBlazor;
using TentacleOracle.Components.Base;
using TentacleOracle.Components.Controls;
using TentacleOracle.Components.Dialog;
using TentacleOracle.Components.Shared;
using TentacleOracle.Enums;
using TentacleOracle.Extensions;
using TentacleOracle.Interfaces;
using TentacleOracle.Models;
using TentacleOracle.Services;

namespace TentacleOracle.Components.Pages;

public partial class Recipes : BasePageWithControlsComponent<RecipesControls>
{
    private static readonly IReadOnlyList<SortableColumnDefinition<Recipe>> RecipeColumns =
    [
        new() { HeaderText = "Recipe", SortKeySelector = recipe => recipe.Name },
        new() { HeaderText = "Linked Dish", SortKeySelector = recipe => recipe.Dish?.Name ?? string.Empty },
        new()
        {
            HeaderText = "Variants",
            SortKeySelector = recipe => string.Join(' ', recipe.Versions.Select(version => version.Name))
        }
    ];

    private readonly HashSet<RecipeVersionType> _activeVersionTypeFilter = [];
    private readonly HashSet<RecipeVersionType> _draftVersionTypeFilter = [];
    private bool _isFilterOpen;

    private string? _loadError;
    private List<Recipe> _recipes = [];
    private bool _recipesLoaded;
    private string _searchTerm = string.Empty;

    [Inject] private IRecipeService RecipeService { get; set; } = null!;

    [Inject] protected RecipeStateService RecipeStateService { get; set; } = null!;

    [Inject] private IDialogService DialogService { get; set; } = null!;

    [Inject] private ILogger<Recipes> Logger { get; set; } = null!;

    private bool HasActiveFilters => _activeVersionTypeFilter.Count > 0;

    private IReadOnlyList<Recipe>? FilteredRecipes =>
        _recipesLoaded
            ? _recipes
                .FilterBySearch(
                    _searchTerm,
                    recipe => recipe.Name,
                    recipe => recipe.Dish?.Name,
                    recipe => string.Join(' ', recipe.Versions.Select(version => version.Name)))
                .ApplyPredicates(MatchesRecipeFilters)
            : null;

    private bool MatchesRecipeFilters(Recipe recipe)
    {
        if (_activeVersionTypeFilter.Count == 0) return true;
        return recipe.Versions.Any(version => _activeVersionTypeFilter.Contains(version.Type));
    }

    private void ToggleFilterPopover()
    {
        if (_isFilterOpen)
        {
            _isFilterOpen = false;
            return;
        }

        _draftVersionTypeFilter.Clear();
        _draftVersionTypeFilter.UnionWith(_activeVersionTypeFilter);
        _isFilterOpen = true;
    }

    private void CloseFilterPopover() => _isFilterOpen = false;

    private void ApplyRecipeFilters()
    {
        _activeVersionTypeFilter.Clear();
        _activeVersionTypeFilter.UnionWith(_draftVersionTypeFilter);
        _isFilterOpen = false;
    }

    private void ResetRecipeFilters()
    {
        _activeVersionTypeFilter.Clear();
        _draftVersionTypeFilter.Clear();
        _isFilterOpen = false;
    }

    private void SetVersionTypeFilter(RecipeVersionType versionType, bool selected)
    {
        if (selected)
        {
            _draftVersionTypeFilter.Add(versionType);
            return;
        }

        _draftVersionTypeFilter.Remove(versionType);
    }

    private void SelectRecipe(Recipe recipe)
    {
        if (!IsDisposed) RecipeStateService.SelectRecipe(recipe);
    }

    private string GetRecipeRowClass(Recipe recipe) =>
        recipe.Id == RecipeStateService.SelectedRecipe?.Id ? "selected" : string.Empty;


    private async Task OpenVersionAsync(Recipe recipe, RecipeVersion version)
    {
        if (IsDisposed || version.Type != RecipeVersionType.Text) return;
        var parameters = new DialogParameters<RecipeVersionDialog>
        {
            { dialog => dialog.RecipeName, recipe.Name },
            { dialog => dialog.DishName, recipe.Dish?.Name },
            { dialog => dialog.Version, version }
        };
        await DialogService.ShowAsync<RecipeVersionDialog>(version.Name, parameters, new DialogOptions
        {
            NoHeader = true,
            FullWidth = true,
            MaxWidth = MaxWidth.Medium
        });
    }


    private async Task LoadRecipesAsync()
    {
        if (IsDisposed) return;
        try
        {
            var selectedRecipeId = RecipeStateService.SelectedRecipe?.Id;
            _recipes = await RecipeService.GetRecipesAsync(LifetimeToken);
            if (IsDisposed) return;

            _recipesLoaded = true;
            _loadError = null;
            if (selectedRecipeId is { } id)
                RecipeStateService.SelectRecipe(_recipes.SingleOrDefault(recipe => recipe.Id == id));
            await InvokeAsync(Refresh);
        }
        catch (OperationCanceledException) when (LifetimeToken.IsCancellationRequested)
        {
            // Expected when leaving the page.
        }
        catch (Exception exception)
        {
            if (IsDisposed) return;
            Logger.LogError(exception, "Could not load recipes.");
            _loadError = "Recipes could not be loaded. Please reload the page.";
            await InvokeAsync(Refresh);
        }
    }

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        if (IsDisposed) return;
        RecipeStateService.OnChange += Refresh;
        RecipeStateService.RecipesChanged += LoadRecipesAsync;
        await LoadRecipesAsync();
    }

    public override void Dispose()
    {
        if (IsDisposed) return;
        RecipeStateService.OnChange -= Refresh;
        RecipeStateService.RecipesChanged -= LoadRecipesAsync;
        base.Dispose();
        GC.SuppressFinalize(this);
    }
}