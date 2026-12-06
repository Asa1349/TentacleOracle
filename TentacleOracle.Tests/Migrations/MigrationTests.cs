using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TentacleOracle.Data;

namespace TentacleOracle.Tests.Migrations;

[TestFixture]
public sealed class MigrationTests
{
    private const string RecipeMigration = "20261206102354_AddRecipes";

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
    public async Task TimestampMigration_PreservesRecipeVersionsAcrossUpgradeAndRollback()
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

        await context.Database.MigrateAsync(RecipeMigration);
        await context.Database.MigrateAsync();

        var restoredVersion = await context.RecipeVersions.SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(restoredVersion.Name, Is.EqualTo("Family recipe"));
            Assert.That(restoredVersion.Ingredients, Is.EqualTo("Flour and cocoa"));
            Assert.That(restoredVersion.Instructions, Is.EqualTo("Bake until ready"));
            Assert.That(restoredVersion.CreatedAt, Is.Not.EqualTo(default(DateTime)));
            Assert.That(restoredVersion.LastEditedAt, Is.EqualTo(restoredVersion.CreatedAt));
        }
    }
}