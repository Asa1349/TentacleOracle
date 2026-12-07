using TentacleOracle.Models;

namespace TentacleOracle.Interfaces;

public interface IRecipeService
{
    Task<List<Recipe>> GetRecipesAsync(CancellationToken cancellationToken = default);

    Task<bool> RecipeNameExistsAsync(string name, int? excludingRecipeId = null,
        CancellationToken cancellationToken = default);

    Task AddRecipeAsync(Recipe recipe, CancellationToken cancellationToken = default);
    Task UpdateRecipeAsync(Recipe recipe, CancellationToken cancellationToken = default);
    Task DeleteRecipeAsync(int id, CancellationToken cancellationToken = default);
}