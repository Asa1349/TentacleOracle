using System.Text;
using Microsoft.EntityFrameworkCore;
using TentacleOracle.Data;
using TentacleOracle.Enums;
using TentacleOracle.Interfaces;
using TentacleOracle.Models;

namespace TentacleOracle.Services;

public sealed class RecipeService(
    IDbContextFactory<AppDbContext> contextFactory,
    IRecipePdfStorage? pdfStorage = null,
    ILogger<RecipeService>? logger = null,
    IRecipeImageStorage? imageStorage = null) : IRecipeService
{
    public async Task<List<Recipe>> GetRecipesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Recipes
            .AsNoTracking()
            .Include(recipe => recipe.Dish)
            .Include(recipe => recipe.Versions)
            .ThenInclude(version => version.Images)
            .OrderBy(recipe => recipe.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> RecipeNameExistsAsync(string name, int? excludingRecipeId = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var normalizedName = NormalizeRecipeName(name);
        var existingNames = await db.Recipes.AsNoTracking()
            .Where(recipe => recipe.Id != excludingRecipeId)
            .Select(recipe => recipe.Name)
            .ToListAsync(cancellationToken);

        return existingNames.Any(existingName => StringComparer.OrdinalIgnoreCase.Equals(
            NormalizeRecipeName(existingName), normalizedName));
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
        var existing = await LoadRecipeForUpdateAsync(db, recipe.Id, cancellationToken);

        existing.Name = recipe.Name.Trim();
        existing.DishId = recipe.DishId;
        var removedFiles = SynchronizeVersions(db, existing, recipe.Versions);

        await db.SaveChangesAsync(cancellationToken);
        await DeletePdfFilesAsync(removedFiles.PdfKeys, cancellationToken);
        await DeleteImageFilesAsync(removedFiles.ImageKeys, cancellationToken);
    }

    public async Task DeleteRecipeAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var recipe = await db.Recipes.Include(item => item.Versions).ThenInclude(version => version.Images)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (recipe == null) return;

        var pdfKeys = recipe.Versions
            .Where(version => version.Type == RecipeVersionType.Pdf)
            .Select(version => version.PdfStorageKey)
            .ToList();
        var imageKeys = recipe.Versions.SelectMany(version => version.Images.Select(image => image.StorageKey))
            .ToList();
        db.Recipes.Remove(recipe);
        await db.SaveChangesAsync(cancellationToken);
        await DeletePdfFilesAsync(pdfKeys, cancellationToken);
        await DeleteImageFilesAsync(imageKeys, cancellationToken);
    }

    private static async Task<Recipe> LoadRecipeForUpdateAsync(AppDbContext db, int recipeId,
        CancellationToken cancellationToken) =>
        await db.Recipes
            .Include(item => item.Versions)
            .ThenInclude(version => version.Images)
            .SingleOrDefaultAsync(item => item.Id == recipeId, cancellationToken)
        ?? throw new InvalidOperationException($"Recipe {recipeId} no longer exists.");

    private static RemovedRecipeFiles SynchronizeVersions(AppDbContext db, Recipe existing,
        ICollection<RecipeVersion> requestedVersions)
    {
        var existingVersions = existing.Versions.ToDictionary(version => version.Id);
        var updatedVersions = new List<RecipeVersion>(requestedVersions.Count);
        var removedImageKeys = new List<string?>();
        var editedAt = DateTime.UtcNow;

        foreach (var version in requestedVersions)
        {
            if (version.Id > 0 && existingVersions.Remove(version.Id, out var existingVersion))
            {
                UpdateExistingVersion(existingVersion, version, editedAt, removedImageKeys);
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
        removedImageKeys.AddRange(existingVersions.Values.SelectMany(version =>
            version.Images.Select(image => image.StorageKey)));
        db.RecipeVersions.RemoveRange(existingVersions.Values);
        existing.Versions = updatedVersions;

        return new RemovedRecipeFiles(removedPdfKeys, removedImageKeys);
    }

    private static void UpdateExistingVersion(RecipeVersion existing, RecipeVersion requested, DateTime editedAt,
        List<string?> removedImageKeys)
    {
        existing.Name = requested.Name.Trim();
        existing.Type = requested.Type;
        existing.Url = requested.Url?.Trim();
        existing.Ingredients = requested.Ingredients.Trim();
        existing.Instructions = requested.Instructions.Trim();
        existing.Servings = requested.Servings;
        existing.CaloriesPerServing = requested.CaloriesPerServing;
        existing.PreparationTimeMinutes = requested.PreparationTimeMinutes;
        existing.LastEditedAt = editedAt;
        existing.Images = SynchronizeImages(existing.Images, requested.Images, removedImageKeys);
    }

    private static List<RecipeVersionImage> SynchronizeImages(ICollection<RecipeVersionImage> existingImages,
        IEnumerable<RecipeVersionImage> requestedImages, List<string?> removedImageKeys)
    {
        var remainingImages = existingImages.ToDictionary(image => image.Id);
        var updatedImages = new List<RecipeVersionImage>();

        foreach (var image in requestedImages)
        {
            if (image.Id > 0 && remainingImages.Remove(image.Id, out var existingImage))
                updatedImages.Add(existingImage);
            else
                updatedImages.Add(CreateImage(image));
        }

        removedImageKeys.AddRange(remainingImages.Values.Select(image => image.StorageKey));
        return updatedImages;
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

    private async Task DeleteImageFilesAsync(IEnumerable<string?> storageKeys, CancellationToken cancellationToken)
    {
        foreach (var storageKey in storageKeys)
        {
            try
            {
                if (imageStorage != null) await imageStorage.DeleteAsync(storageKey, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger?.LogWarning(exception, "Could not remove recipe image {StorageKey}.", storageKey);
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
        Servings = version.Servings,
        CaloriesPerServing = version.CaloriesPerServing,
        PreparationTimeMinutes = version.PreparationTimeMinutes,
        Ingredients = version.Ingredients.Trim(),
        Instructions = version.Instructions.Trim(),
        Images = version.Images.Select(CreateImage).ToList(),
        CreatedAt = createdAt,
        LastEditedAt = createdAt
    };

    private static RecipeVersionImage CreateImage(RecipeVersionImage image) => new()
    {
        StorageKey = image.StorageKey,
        FileName = image.FileName,
        Extension = image.Extension,
        SizeBytes = image.SizeBytes
    };

    private static string NormalizeRecipeName(string name) => name.Trim().Normalize(NormalizationForm.FormKC);

    private sealed record RemovedRecipeFiles(
        IReadOnlyCollection<string?> PdfKeys,
        IReadOnlyCollection<string?> ImageKeys);
}