using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TentacleOracle.Data;

namespace TentacleOracle.Tests.Migrations;

[TestFixture]
public sealed class MigrationTests
{
    private const string RecipeMigration = "20261206102354_AddRecipes";
    private const string ImageMigration = "20261206160000_AddRecipeVersionImages";

    [Test]
    public async Task MigrateAsync_FromEmptyDatabase_AppliesEveryMigration()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);

        await context.Database.MigrateAsync();

        Assert.That(await context.Database.GetAppliedMigrationsAsync(),
            Is.EqualTo(context.Database.GetMigrations()));
    }

    [Test]
    public async Task TimestampMigration_PreservesRecipeVersionsAcrossUpgrade()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.MigrateAsync(RecipeMigration);
        await context.Database.ExecuteSqlRawAsync("""
                                                  INSERT INTO Recipes (Name, DishId) VALUES ('Chocolate cake', NULL);
                                                  INSERT INTO RecipeVersions (Name, Ingredients, Instructions, RecipeId)
                                                  VALUES ('Family recipe', 'Flour and cocoa', 'Bake until ready', last_insert_rowid());
                                                  """);

        await context.Database.MigrateAsync();

        var version = await context.RecipeVersions.SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(version.Name, Is.EqualTo("Family recipe"));
            Assert.That(version.Ingredients, Is.EqualTo("Flour and cocoa"));
            Assert.That(version.Instructions, Is.EqualTo("Bake until ready"));
            Assert.That(version.CreatedAt, Is.Not.EqualTo(default(DateTime)));
            Assert.That(version.LastEditedAt, Is.EqualTo(version.CreatedAt));
        }
    }

    [Test]
    public async Task RecipeMetadataMigration_PreservesExistingVersionsWithEmptyMetadata()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.MigrateAsync(ImageMigration);
        await context.Database.ExecuteSqlRawAsync("""
                                                  INSERT INTO Recipes (Name, DishId) VALUES ('Margarita', NULL);
                                                  INSERT INTO RecipeVersions (Name, Ingredients, Instructions, RecipeId)
                                                  VALUES ('Classic', 'Tequila', 'Shake', last_insert_rowid());
                                                  """);

        await context.Database.MigrateAsync();

        var version = await context.RecipeVersions.SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(version.Name, Is.EqualTo("Classic"));
            Assert.That(version.Ingredients, Is.EqualTo("Tequila"));
            Assert.That(version.Instructions, Is.EqualTo("Shake"));
            Assert.That(version.Servings, Is.Null);
            Assert.That(version.CaloriesPerServing, Is.Null);
            Assert.That(version.PreparationTimeMinutes, Is.Null);
        }
    }
}