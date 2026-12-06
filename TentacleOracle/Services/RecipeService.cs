using Microsoft.EntityFrameworkCore;
using TentacleOracle.Data;
using TentacleOracle.Models;

namespace TentacleOracle.Services;

public sealed class RecipeService(IDbContextFactory<AppDbContext> contextFactory) : IRecipeService
{
    public async Task<List<Recipe>> GetRecipesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Recipes
            .AsNoTracking()
            .Include(recipe => recipe.Dish)
            .Include(recipe => recipe.Versions)
            .OrderBy(recipe => recipe.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task AddRecipeAsync(Recipe recipe, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = new Recipe
        {
            Name = recipe.Name.Trim(),
            DishId = recipe.DishId,
            Versions = recipe.Versions.Select(CreateVersion).ToList()
        };
        db.Recipes.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateRecipeAsync(Recipe recipe, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await db.Recipes
                           .Include(item => item.Versions)
                           .SingleOrDefaultAsync(item => item.Id == recipe.Id, cancellationToken)
                       ?? throw new InvalidOperationException($"Recipe {recipe.Id} no longer exists.");

        existing.Name = recipe.Name.Trim();
        existing.DishId = recipe.DishId;
        db.RecipeVersions.RemoveRange(existing.Versions);
        existing.Versions = recipe.Versions.Select(CreateVersion).ToList();
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteRecipeAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var recipe = await db.Recipes.FindAsync([id], cancellationToken);
        if (recipe == null) return;

        db.Recipes.Remove(recipe);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static RecipeVersion CreateVersion(RecipeVersion version) => new()
    {
        Name = version.Name.Trim(),
        Ingredients = version.Ingredients.Trim(),
        Instructions = version.Instructions.Trim()
    };
}