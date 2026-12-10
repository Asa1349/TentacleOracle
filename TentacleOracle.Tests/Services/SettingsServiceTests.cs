using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using TentacleOracle.Models;
using TentacleOracle.Services;
using TentacleOracle.Tests.TestData;

namespace TentacleOracle.Tests.Services;

[TestFixture]
public sealed class SettingsServiceTests
{
    [Test]
    public async Task GetMealCountAsync_ReturnsPersistedCount()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await using (var context = await database.ContextFactory.CreateDbContextAsync())
        {
            var settings = await context.AppSettings.SingleAsync(item => item.Id == 1);
            settings.MealCount = 12;
            await context.SaveChangesAsync();
        }

        var result = await new SettingsService(database.ContextFactory).GetMealCountAsync();

        Assert.That(result, Is.EqualTo(12));
    }

    [Test]
    public async Task GetMealCountAsync_WhenNoSettingsExist_ReturnsDefault()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await using (var context = await database.ContextFactory.CreateDbContextAsync())
        {
            context.AppSettings.RemoveRange(context.AppSettings);
            await context.SaveChangesAsync();
        }

        var result = await new SettingsService(database.ContextFactory).GetMealCountAsync();

        Assert.That(result, Is.EqualTo(AppSettings.DefaultMealCount));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task SaveSettingsAsync_InsertsOrUpdatesSettings(bool rowExists)
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        if (!rowExists)
        {
            await using var context = await database.ContextFactory.CreateDbContextAsync();
            context.AppSettings.RemoveRange(context.AppSettings);
            await context.SaveChangesAsync();
        }

        var service = new SettingsService(database.ContextFactory);

        await service.SaveSettingsAsync(new AppSettings
        {
            MealCount = 14,
            RatingNames = [" Mama ", "Rating B", "Rating C", "Kind 2"],
            RatingFieldEnabled = [true, false, true, true]
        });

        await using var verification = await database.ContextFactory.CreateDbContextAsync();
        var settings = await verification.AppSettings.SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.Id, Is.EqualTo(1));
            Assert.That(settings.MealCount, Is.EqualTo(14));
            Assert.That(settings.RatingNames, Is.EqualTo(["Mama", "Rating B", "Rating C", "Kind 2"]));
            Assert.That(settings.RatingFieldEnabled, Is.EqualTo(new[] { true, false, true, true }));
        }
    }

    [TestCase(0)]
    [TestCase(26)]
    public async Task SaveSettingsAsync_InvalidRatingName_ThrowsWithoutDatabaseWrite(int nameLength)
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new SettingsService(database.ContextFactory);
        var input = new AppSettings
        {
            RatingNames =
            {
                [0] = new string('x', nameLength)
            }
        };

        Assert.ThrowsAsync<ValidationException>(() => service.SaveSettingsAsync(input));

        var saved = await service.GetSettingsAsync();
        Assert.That(saved.RatingNames, Is.EqualTo(new AppSettings().RatingNames));
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public async Task SaveSettingsAsync_InactiveRatingMayHaveNoName(string? name)
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new SettingsService(database.ContextFactory);
        var input = new AppSettings
        {
            RatingNames = ["Rating A", "Rating B", name, null],
            RatingFieldEnabled = [true, true, false, false]
        };

        await service.SaveSettingsAsync(input);

        var saved = await service.GetSettingsAsync();
        Assert.That(saved.RatingNames, Is.EqualTo(new[] { "Rating A", "Rating B", null, null }));
    }

    [TestCase(0)]
    [TestCase(29)]
    public async Task SaveSettingsAsync_OutOfRangeMealCount_ThrowsWithoutDatabaseWrite(int mealCount)
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new SettingsService(database.ContextFactory);

        Assert.ThrowsAsync<ValidationException>(() => service.SaveSettingsAsync(new AppSettings
        {
            MealCount = mealCount,
        }));

        await using var verification = await database.ContextFactory.CreateDbContextAsync();
        var settings = await verification.AppSettings.SingleAsync(item => item.Id == 1);
        Assert.That(settings.MealCount, Is.EqualTo(AppSettings.DefaultMealCount));
    }

    [Test]
    public async Task SaveSettingsAsync_NoRatingFieldEnabled_ThrowsWithoutDatabaseWrite()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new SettingsService(database.ContextFactory);

        Assert.ThrowsAsync<ValidationException>(() => service.SaveSettingsAsync(new AppSettings
        {
            RatingFieldEnabled = [false, false, false, false]
        }));

        var saved = await service.GetSettingsAsync();
        Assert.That(saved.RatingFieldEnabled, Is.EqualTo(new[] { true, true, false, false }));
    }
}