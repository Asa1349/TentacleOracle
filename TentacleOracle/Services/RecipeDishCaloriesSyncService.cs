using Microsoft.EntityFrameworkCore;
using TentacleOracle.Data;
using TentacleOracle.Interfaces;

namespace TentacleOracle.Services;

public sealed class RecipeDishCaloriesSyncService(
    IDbContextFactory<AppDbContext> contextFactory,
    IDishService dishService) : IRecipeDishCaloriesSyncService
{
    public async Task<RecipeKcalConflict?> GetConflictAsync(int? dishId, int? recipeCaloriesPerServing,
        CancellationToken cancellationToken = default)
    {
        if (dishId is not { } id || recipeCaloriesPerServing is not { } recipeKcal)
            return null;

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var dish = await db.Dishes.AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new { item.Id, item.Name, item.Kcal })
            .SingleOrDefaultAsync(cancellationToken);

        if (dish == null || dish.Kcal == recipeKcal)
            return null;

        return new RecipeKcalConflict(dish.Id, dish.Name, dish.Kcal, recipeKcal);
    }

    public async Task<bool> ApplyDecisionAsync(RecipeKcalConflict conflict, bool overwriteDishKcal,
        CancellationToken cancellationToken = default)
    {
        if (!overwriteDishKcal)
            return false;

        await dishService.UpdateDishKcalAsync(conflict.DishId, conflict.RecipeKcal, cancellationToken);
        return true;
    }
}