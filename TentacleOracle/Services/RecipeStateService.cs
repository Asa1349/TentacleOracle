using TentacleOracle.Extensions;
using TentacleOracle.Models;

namespace TentacleOracle.Services;

public sealed class RecipeStateService
{
    public Recipe? SelectedRecipe { get; private set; }

    public event Action? OnChange;
    public event Func<Task>? RecipesChanged;

    public void SelectRecipe(Recipe? recipe)
    {
        SelectedRecipe = recipe;
        OnChange?.Invoke();
    }

    public Task NotifyRecipesChangedAsync() => RecipesChanged.InvokeSequentiallyAsync();
}