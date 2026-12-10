using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TentacleOracle.Data;

namespace TentacleOracle.Tests.Migrations;

[TestFixture]
public sealed class MigrationTests
{
    private const string RecipeMigration = "20261206102354_AddRecipes";
    private const string ImageMigration = "20261206160000_AddRecipeVersionImages";
    private const string DishRatingsMigration = "20261210133730_StoreDishRatingsAsJson";

    [Test]
    public async Task RatingsMigration_StoresLegacyRatingsInASingleJsonColumnAndPreservesMealCount()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var context = new AppDbContext(options);
        await context.Database.MigrateAsync("20261208140717_LimitRecipeTextFields");
        await context.Database.ExecuteSqlRawAsync("""
                                                  INSERT INTO Dishes (Name, Category, Kcal, Effort, RatingA, RatingR)
                                                  VALUES ('Pasta', '', 500, 1, 2, 4);
                                                  UPDATE AppSettings SET MealCount = 12 WHERE Id = 1;
                                                  """);

        await context.Database.MigrateAsync();

        var dish = await context.Dishes.SingleAsync();
        var settings = await context.AppSettings.SingleAsync();
        var storedRatings = await context.Database.SqlQueryRaw<string>("SELECT Ratings AS Value FROM Dishes")
            .SingleAsync();
        var ratingColumns = await context.Database.SqlQueryRaw<string>(
            "SELECT name AS Value FROM pragma_table_info('Dishes') WHERE name LIKE 'Rating%'").ToListAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(dish.Ratings, Is.EqualTo([2, 4]));
            Assert.That(dish.NutritionTags, Is.Empty);
            Assert.That(storedRatings, Is.EqualTo("[2,4]"));
            Assert.That(ratingColumns, Is.EqualTo(["Ratings"]));
            Assert.That(settings.MealCount, Is.EqualTo(12));
            Assert.That(settings.RatingFieldEnabled, Is.EqualTo(new[] { true, true, false, false }));
            Assert.That(settings.RatingNames, Is.EqualTo(["Rating A", "Rating B", "Rating C", "Rating D"]));
        }
    }

    [Test]
    public async Task RatingNamesMigration_PreservesCustomNamesAndVisibilityInBothDirections()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var context = new AppDbContext(options);
        await context.Database.MigrateAsync(DishRatingsMigration);
        await context.Database.ExecuteSqlRawAsync("""
                                                  UPDATE AppSettings SET MealCount = 12, RatingFieldCount = 3,
                                                      RatingName1 = 'Mama', RatingName2 = 'Papa',
                                                      RatingName3 = 'Kind "1"', RatingName4 = 'Kind 2'
                                                  WHERE Id = 1;
                                                  """);

        await context.Database.MigrateAsync();

        var expectedNames = new[] { "Mama", "Papa", "Kind \"1\"", "Kind 2" };
        var settings = await context.AppSettings.AsNoTracking().SingleAsync();
        var storedNames = await context.Database.SqlQueryRaw<string>("SELECT RatingNames AS Value FROM AppSettings")
            .SingleAsync();
        var nameColumns = await context.Database.SqlQueryRaw<string>(
            "SELECT name AS Value FROM pragma_table_info('AppSettings') WHERE name LIKE 'RatingName%'").ToListAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.RatingNames, Is.EqualTo(expectedNames));
            Assert.That(JsonSerializer.Deserialize<string[]>(storedNames), Is.EqualTo(expectedNames));
            Assert.That(nameColumns, Is.EqualTo(["RatingNames"]));
            Assert.That(settings.RatingFieldEnabled, Is.EqualTo(new[] { true, true, true, false }));
            Assert.That(settings.MealCount, Is.EqualTo(12));
        }

        await context.Database.MigrateAsync(DishRatingsMigration);

        var rolledBackNames = await context.Database.SqlQueryRaw<string>(
                "SELECT json_array(RatingName1, RatingName2, RatingName3, RatingName4) AS Value FROM AppSettings")
            .SingleAsync();
        var rolledBackFieldCount = await context.Database.SqlQueryRaw<int>(
            "SELECT RatingFieldCount AS Value FROM AppSettings").SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(JsonSerializer.Deserialize<string[]>(rolledBackNames), Is.EqualTo(expectedNames));
            Assert.That(rolledBackFieldCount, Is.EqualTo(3));
        }
    }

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