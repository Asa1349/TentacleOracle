namespace TentacleOracle.Interfaces;

public interface IRecipeDishCaloriesSyncService
{
    Task<RecipeKcalConflict?> GetConflictAsync(int? dishId, int? recipeCaloriesPerServing,
        CancellationToken cancellationToken = default);

    Task<bool> ApplyDecisionAsync(RecipeKcalConflict conflict, bool overwriteDishKcal,
        CancellationToken cancellationToken = default);
}

public sealed record RecipeKcalConflict(int DishId, string DishName, int DishKcal, int RecipeKcal);