using Microsoft.EntityFrameworkCore;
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
    public async Task AddRecipeAsync_PersistsStandaloneRecipeAndMultipleVersions()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var recipe = CreateRecipe("Chocolate cake", null,
            CreateVersion("Small", "Flour", "Bake"), CreateVersion("Large", "More flour", "Bake longer"));

        await new RecipeService(database.ContextFactory).AddRecipeAsync(recipe);

        await using var context = await database.ContextFactory.CreateDbContextAsync();
        var persisted = await context.Recipes.Include(item => item.Versions).SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(persisted.DishId, Is.Null);
            Assert.That(persisted.Versions.Select(version => version.Name),
                Is.EquivalentTo(new[] { "Small", "Large" }));
        }
    }

    [Test]
    public async Task UpdateRecipeAsync_UpdatesRecipeAndReplacesVersions()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var existing = CreateRecipe("Old name", null, CreateVersion("Old version", "Old ingredients", "Old steps"));
        await using (var context = await database.ContextFactory.CreateDbContextAsync())
        {
            context.Recipes.Add(existing);
            await context.SaveChangesAsync();
        }

        var updated = CreateRecipe("New name", null, CreateVersion("New version", "New ingredients", "New steps"));
        updated.Id = existing.Id;
        await new RecipeService(database.ContextFactory).UpdateRecipeAsync(updated);

        await using var verification = await database.ContextFactory.CreateDbContextAsync();
        var persisted = await verification.Recipes.Include(item => item.Versions).SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(persisted.Name, Is.EqualTo("New name"));
            Assert.That(persisted.Versions, Has.Count.EqualTo(1));
            Assert.That(persisted.Versions.Single().Name, Is.EqualTo("New version"));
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