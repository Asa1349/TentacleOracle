using Microsoft.EntityFrameworkCore;
using Moq;
using TentacleOracle.Enums;
using TentacleOracle.Interfaces;
using TentacleOracle.Models;
using TentacleOracle.Services;
using TentacleOracle.Tests.TestData;

namespace TentacleOracle.Tests.Services;

[TestFixture]
public sealed class RecipeServiceTests
{
    [Test]
    public async Task GetRecipesAsync_ReturnsLinkedDishAndVersions()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var dish = CreateDish("Soup");
        var recipe = CreateRecipe("Nockerlsuppe", dish.Id,
            CreateVersion("Classic", "Semolina", "Simmer"));
        await using (var context = await database.ContextFactory.CreateDbContextAsync())
        {
            context.Dishes.Add(dish);
            recipe.Dish = dish;
            context.Recipes.Add(recipe);
            await context.SaveChangesAsync();
        }

        var result = await new RecipeService(database.ContextFactory).GetRecipesAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Dish?.Name, Is.EqualTo("Soup"));
            Assert.That(result[0].Versions.Single().Name, Is.EqualTo("Classic"));
        }
    }

    [Test]
    public async Task RecipeNameExistsAsync_IgnoresCaseAndSurroundingWhitespaceAndCanExcludeCurrentRecipe()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var recipe = CreateRecipe("Rührei", null, CreateVersion("Standard", "Eggs", "Cook"));
        await using (var context = await database.ContextFactory.CreateDbContextAsync())
        {
            context.Recipes.Add(recipe);
            await context.SaveChangesAsync();
        }

        var service = new RecipeService(database.ContextFactory);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await service.RecipeNameExistsAsync("  RÜHREI  "), Is.True);
            Assert.That(await service.RecipeNameExistsAsync("Rührei", recipe.Id), Is.False);
            Assert.That(await service.RecipeNameExistsAsync("Omelette"), Is.False);
        }
    }

    [Test]
    public async Task AddRecipeAsync_PersistsStandaloneRecipeAndMultipleVersions()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var recipe = CreateRecipe("Chocolate cake", null,
            new RecipeVersion
            {
                Name = "Small",
                Ingredients = "Flour",
                Instructions = "Bake",
                Servings = 4,
                CaloriesPerServing = 350,
                PreparationTimeMinutes = 45,
                Images =
                [
                    new RecipeVersionImage
                    {
                        StorageKey = "image-key",
                        FileName = "cake.jpg",
                        Extension = ".jpg",
                        SizeBytes = 1234
                    }
                ]
            },
            CreateVersion("Large", "More flour", "Bake longer"));

        await new RecipeService(database.ContextFactory).AddRecipeAsync(recipe);

        await using var context = await database.ContextFactory.CreateDbContextAsync();
        var persisted = await context.Recipes.Include(item => item.Versions)
            .ThenInclude(version => version.Images).SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(persisted.DishId, Is.Null);
            Assert.That(persisted.Versions.Select(version => version.Name),
                Is.EquivalentTo(new[] { "Small", "Large" }));
            var smallVersion = persisted.Versions.Single(version => version.Name == "Small");
            Assert.That(smallVersion.Images.Single().FileName, Is.EqualTo("cake.jpg"));
            Assert.That(smallVersion.Servings, Is.EqualTo(4));
            Assert.That(smallVersion.CaloriesPerServing, Is.EqualTo(350));
            Assert.That(smallVersion.PreparationTimeMinutes, Is.EqualTo(45));
        }
    }

    [Test]
    public async Task UpdateRecipeAsync_RemovesDeletedImageFromStorage()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var image = new RecipeVersionImage
        {
            StorageKey = "removed-image",
            FileName = "cake.png",
            Extension = ".png",
            SizeBytes = 4321
        };
        var existingVersion = CreateVersion("Standard", "Flour", "Bake");
        existingVersion.Images.Add(image);
        var existing = CreateRecipe("Cake", null, existingVersion);
        await using (var context = await database.ContextFactory.CreateDbContextAsync())
        {
            context.Recipes.Add(existing);
            await context.SaveChangesAsync();
        }

        var imageStorage = new Mock<IRecipeImageStorage>(MockBehavior.Strict);
        imageStorage.Setup(storage => storage.DeleteAsync("removed-image", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var updatedVersion = CreateVersion("Standard", "Flour", "Bake");
        updatedVersion.Id = existingVersion.Id;
        var updated = CreateRecipe("Cake", null, updatedVersion);
        updated.Id = existing.Id;

        await new RecipeService(database.ContextFactory, imageStorage: imageStorage.Object).UpdateRecipeAsync(updated);

        await using var verification = await database.ContextFactory.CreateDbContextAsync();
        Assert.That(await verification.RecipeVersionImages.CountAsync(), Is.Zero);
        imageStorage.VerifyAll();
    }

    [Test]
    public async Task AddRecipeAsync_PersistsUrlVersion()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var url = "https://example.com/recipe";
        var recipe = CreateRecipe("Soup", null, new RecipeVersion
        {
            Type = RecipeVersionType.Url,
            Name = "Chefkoch",
            Url = url,
            Ingredients = string.Empty,
            Instructions = string.Empty
        });

        await new RecipeService(database.ContextFactory).AddRecipeAsync(recipe);

        await using var context = await database.ContextFactory.CreateDbContextAsync();
        var persisted = await context.RecipeVersions.SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(persisted.Type, Is.EqualTo(RecipeVersionType.Url));
            Assert.That(persisted.Name, Is.EqualTo("Chefkoch"));
            Assert.That(persisted.Url, Is.EqualTo(url));
        }
    }

    [Test]
    public async Task UpdateRecipeAsync_UpdatesRecipeAndVersionTimestamps()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var createdAt = DateTime.UtcNow.AddDays(-1);
        var existingVersion = CreateVersion("Old version", "Old ingredients", "Old steps");
        existingVersion.CreatedAt = createdAt;
        existingVersion.LastEditedAt = createdAt;
        var existing = CreateRecipe("Old name", null, existingVersion);
        await using (var context = await database.ContextFactory.CreateDbContextAsync())
        {
            context.Recipes.Add(existing);
            await context.SaveChangesAsync();
        }

        var updatedVersion = CreateVersion("New version", "New ingredients", "New steps");
        updatedVersion.Id = existingVersion.Id;
        updatedVersion.Servings = 6;
        updatedVersion.CaloriesPerServing = 280;
        updatedVersion.PreparationTimeMinutes = 30;
        var updated = CreateRecipe("New name", null, updatedVersion);
        updated.Id = existing.Id;
        await new RecipeService(database.ContextFactory).UpdateRecipeAsync(updated);

        await using var verification = await database.ContextFactory.CreateDbContextAsync();
        var persisted = await verification.Recipes.Include(item => item.Versions).SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(persisted.Name, Is.EqualTo("New name"));
            Assert.That(persisted.Versions, Has.Count.EqualTo(1));
            Assert.That(persisted.Versions.Single().Name, Is.EqualTo("New version"));
            Assert.That(persisted.Versions.Single().CreatedAt, Is.EqualTo(createdAt));
            Assert.That(persisted.Versions.Single().LastEditedAt, Is.GreaterThan(createdAt));
            Assert.That(persisted.Versions.Single().Servings, Is.EqualTo(6));
            Assert.That(persisted.Versions.Single().CaloriesPerServing, Is.EqualTo(280));
            Assert.That(persisted.Versions.Single().PreparationTimeMinutes, Is.EqualTo(30));
        }
    }

    [Test]
    public async Task DeleteRecipeAsync_DeletesRecipeAndVersions()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var recipe = CreateRecipe("To delete", null, CreateVersion("Standard", "Ingredients", "Steps"));
        await using (var context = await database.ContextFactory.CreateDbContextAsync())
        {
            context.Recipes.Add(recipe);
            await context.SaveChangesAsync();
        }

        await new RecipeService(database.ContextFactory).DeleteRecipeAsync(recipe.Id);

        await using var verification = await database.ContextFactory.CreateDbContextAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await verification.Recipes.CountAsync(), Is.Zero);
            Assert.That(await verification.RecipeVersions.CountAsync(), Is.Zero);
        }
    }

    [Test]
    public async Task DeletingDish_KeepsRecipeAndClearsOptionalLink()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var dish = CreateDish("Soup");
        var recipe = CreateRecipe("Soup recipe", dish.Id, CreateVersion("Standard", "Ingredients", "Steps"));
        await using (var context = await database.ContextFactory.CreateDbContextAsync())
        {
            context.Dishes.Add(dish);
            recipe.Dish = dish;
            context.Recipes.Add(recipe);
            await context.SaveChangesAsync();
        }

        await using (var context = await database.ContextFactory.CreateDbContextAsync())
        {
            context.Dishes.Remove(await context.Dishes.SingleAsync());
            await context.SaveChangesAsync();
        }

        await using var verification = await database.ContextFactory.CreateDbContextAsync();
        var persisted = await verification.Recipes.Include(item => item.Versions).SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(persisted.DishId, Is.Null);
            Assert.That(persisted.Name, Is.EqualTo("Soup recipe"));
            Assert.That(persisted.Versions, Has.Count.EqualTo(1));
        }
    }

    private static Dish CreateDish(string name) => new() { Name = name, Category = "Test" };

    private static Recipe CreateRecipe(string name, int? dishId, params RecipeVersion[] versions) => new()
    {
        Name = name,
        DishId = dishId,
        Versions = versions
    };

    private static RecipeVersion CreateVersion(string name, string ingredients, string instructions) => new()
    {
        Name = name,
        Ingredients = ingredients,
        Instructions = instructions
    };
}