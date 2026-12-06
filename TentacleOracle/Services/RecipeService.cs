using Microsoft.EntityFrameworkCore;
using TentacleOracle.Data;
using TentacleOracle.Enums;
using TentacleOracle.Models;

namespace TentacleOracle.Services;

public sealed class RecipeService(
    IDbContextFactory<AppDbContext> contextFactory,
    IRecipePdfStorage? pdfStorage = null,
    ILogger<RecipeService>? logger = null) : IRecipeService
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
        var existingVersions = existing.Versions.ToDictionary(version => version.Id);
        var updatedVersions = new List<RecipeVersion>();
        var editedAt = DateTime.UtcNow;
        foreach (var version in recipe.Versions)
        {
            if (version.Id > 0 && existingVersions.Remove(version.Id, out var existingVersion))
            {
                existingVersion.Name = version.Name.Trim();
                existingVersion.Type = version.Type;
                existingVersion.Url = version.Url?.Trim();
                existingVersion.Ingredients = version.Ingredients.Trim();
                existingVersion.Instructions = version.Instructions.Trim();
                existingVersion.LastEditedAt = editedAt;
                updatedVersions.Add(existingVersion);
            }
            else
            {
                updatedVersions.Add(CreateVersion(version, editedAt));
            }
        }

        var removedPdfKeys = existingVersions.Values
            .Where(version => version.Type == RecipeVersionType.Pdf)
            .Select(version => version.PdfStorageKey)
            .ToList();
        db.RecipeVersions.RemoveRange(existingVersions.Values);
        existing.Versions = updatedVersions;
        await db.SaveChangesAsync(cancellationToken);
        await DeletePdfFilesAsync(removedPdfKeys, cancellationToken);
    }

    public async Task DeleteRecipeAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var recipe = await db.Recipes.Include(item => item.Versions)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (recipe == null) return;

        var pdfKeys = recipe.Versions
            .Where(version => version.Type == RecipeVersionType.Pdf)
            .Select(version => version.PdfStorageKey)
            .ToList();
        db.Recipes.Remove(recipe);
        await db.SaveChangesAsync(cancellationToken);
        await DeletePdfFilesAsync(pdfKeys, cancellationToken);
    }

    private async Task DeletePdfFilesAsync(IEnumerable<string?> storageKeys, CancellationToken cancellationToken)
    {
        foreach (var storageKey in storageKeys)
        {
            try
            {
                if (pdfStorage != null) await pdfStorage.DeleteAsync(storageKey, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger?.LogWarning(exception, "Could not remove recipe PDF {StorageKey}.", storageKey);
            }
        }
    }

    private static RecipeVersion CreateVersion(RecipeVersion version) => CreateVersion(version, DateTime.UtcNow);

    private static RecipeVersion CreateVersion(RecipeVersion version, DateTime createdAt) => new()
    {
        Name = version.Name.Trim(),
        Type = version.Type,
        Url = version.Url?.Trim(),
        PdfStorageKey = version.PdfStorageKey,
        PdfFileName = version.PdfFileName,
        PdfSizeBytes = version.PdfSizeBytes,
        Ingredients = version.Ingredients.Trim(),
        Instructions = version.Instructions.Trim(),
        CreatedAt = createdAt,
        LastEditedAt = createdAt
    };
}