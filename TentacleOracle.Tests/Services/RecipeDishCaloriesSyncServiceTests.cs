using Microsoft.EntityFrameworkCore;
using Moq;
using TentacleOracle.Data;
using TentacleOracle.Interfaces;
using TentacleOracle.Models;
using TentacleOracle.Services;
using TentacleOracle.Tests.TestData;

namespace TentacleOracle.Tests.Services;

[TestFixture]
public sealed class RecipeDishCaloriesSyncServiceTests
{
    [Test]
    public async Task GetConflictAsync_ReturnsNull_WhenDishIdMissing()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new RecipeDishCaloriesSyncService(database.ContextFactory, Mock.Of<IDishService>());

        var result = await service.GetConflictAsync(null, 450);

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetConflictAsync_ReturnsNull_WhenRecipeCaloriesMissing()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new RecipeDishCaloriesSyncService(database.ContextFactory, Mock.Of<IDishService>());

        var result = await service.GetConflictAsync(1, null);

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetConflictAsync_ReturnsNull_WhenDishMissingOrEqualCalories()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new RecipeDishCaloriesSyncService(database.ContextFactory, Mock.Of<IDishService>());

        await using (var context = await database.ContextFactory.CreateDbContextAsync())
        {
            context.Dishes.Add(new Dish { Name = "Soup", Category = "Main", Kcal = 500 });
            await context.SaveChangesAsync();
        }

        await using var verification = await database.ContextFactory.CreateDbContextAsync();
        var dishId = await verification.Dishes.Select(dish => dish.Id).SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await service.GetConflictAsync(int.MaxValue, 500), Is.Null);
            Assert.That(await service.GetConflictAsync(dishId, 500), Is.Null);
        }
    }

    [Test]
    public async Task GetConflictAsync_ReturnsConflict_WhenCaloriesDiffer()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        int dishId;
        await using (var context = await database.ContextFactory.CreateDbContextAsync())
        {
            var dish = new Dish { Name = "Soup", Category = "Main", Kcal = 420 };
            context.Dishes.Add(dish);
            await context.SaveChangesAsync();
            dishId = dish.Id;
        }

        var service = new RecipeDishCaloriesSyncService(database.ContextFactory, Mock.Of<IDishService>());

        var result = await service.GetConflictAsync(dishId, 530);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.DishId, Is.EqualTo(dishId));
            Assert.That(result.DishName, Is.EqualTo("Soup"));
            Assert.That(result.DishKcal, Is.EqualTo(420));
            Assert.That(result.RecipeKcal, Is.EqualTo(530));
        }
    }

    [Test]
    public async Task ApplyDecisionAsync_ReturnsFalse_WhenOverwriteDisabled()
    {
        var dishService = new Mock<IDishService>(MockBehavior.Strict);
        var service = new RecipeDishCaloriesSyncService(Mock.Of<IDbContextFactory<AppDbContext>>(), dishService.Object);
        var conflict = new RecipeKcalConflict(4, "Soup", 420, 530);

        var result = await service.ApplyDecisionAsync(conflict, overwriteDishKcal: false);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.False);
            dishService.VerifyNoOtherCalls();
        }
    }

    [Test]
    public async Task ApplyDecisionAsync_UpdatesDishKcal_WhenOverwriteEnabled()
    {
        var dishService = new Mock<IDishService>(MockBehavior.Strict);
        dishService.Setup(service => service.UpdateDishKcalAsync(4, 530, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var syncService = new RecipeDishCaloriesSyncService(Mock.Of<IDbContextFactory<AppDbContext>>(),
            dishService.Object);
        var conflict = new RecipeKcalConflict(4, "Soup", 420, 530);

        var result = await syncService.ApplyDecisionAsync(conflict, overwriteDishKcal: true);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.True);
            dishService.VerifyAll();
        }
    }
}