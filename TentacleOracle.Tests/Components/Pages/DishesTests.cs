using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using MudBlazor.Services;
using TentacleOracle.BusinessLogic;
using TentacleOracle.Components.Pages;
using TentacleOracle.Enums;
using TentacleOracle.Interfaces;
using TentacleOracle.Models;
using TentacleOracle.Services;
using TentacleOracle.Tests.TestData;
using TestContext = Bunit.TestContext;

namespace TentacleOracle.Tests.Components.Pages;

[TestFixture]
public sealed class DishesTests
{
    [Test]
    public async Task SelectingDishAndAddingIt_RendersItInGeneratedMealList()
    {
        using var context = new TestContext();
        var dish = DishFactory.Create(1, "Test dinner");
        var cut = RenderDishes(context, dish);

        await cut.Find("tbody tr").ClickAsync(new MouseEventArgs());
        await cut.Find("button[aria-label='Add to plan']").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.Services.GetRequiredService<DishStateService>().SelectedDish, Is.SameAs(dish));
            Assert.That(cut.Find(".generated-meal-list").TextContent, Does.Contain("Test dinner"));
            Assert.That(cut.Find("button[aria-label='Remove from plan']").HasAttribute("disabled"), Is.False);
        }
    }

    [TestCaseSource(typeof(DishRatingCases), nameof(DishRatingCases.StarIcons))]
    public void Rating_RendersExpectedStars(int ratingA, int ratingB, int full, int half, int empty)
    {
        using var context = new TestContext();
        var cut = RenderDishes(context, DishFactory.Create(ratings: [ratingA, ratingB]));
        var expectedIcons = Enumerable.Repeat(Icons.Material.Filled.Star, full)
            .Concat(Enumerable.Repeat(Icons.Material.Filled.StarHalf, half))
            .Concat(Enumerable.Repeat(Icons.Material.Filled.StarBorder, empty));

        Assert.That(cut.FindComponents<MudIcon>().Where(icon => icon.Instance.Class == "dish-rating-star")
            .Select(icon => icon.Instance.Icon), Is.EqualTo(expectedIcons));
        if (ratingA == 0 && ratingB == 0)
            Assert.That(cut.Find("tbody [aria-label='Not rated']").TextContent, Is.EqualTo("-"));
    }

    [Test]
    public void Rating_AveragesOnlyIndividuallyEnabledFields()
    {
        using var context = new TestContext();
        var dish = DishFactory.Create(ratings: [5, 1, 1, 5]);
        var cut = RenderDishes(context, [true, false, true, false], dish);
        var expectedIcons = Enumerable.Repeat(Icons.Material.Filled.Star, 3)
            .Concat(Enumerable.Repeat(Icons.Material.Filled.StarBorder, 2));

        Assert.That(cut.FindComponents<MudIcon>().Where(icon => icon.Instance.Class == "dish-rating-star")
            .Select(icon => icon.Instance.Icon), Is.EqualTo(expectedIcons));
    }

    [Test]
    public void Effort_RendersHourglassesAndDescriptionTooltip()
    {
        using var context = new TestContext();
        var dish = new Dish { Name = "Quick dish", Effort = 3 };
        var cut = RenderDishes(context, dish);
        var effortIcons = cut.FindAll(".dish-effort-icons .mud-icon-root");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(effortIcons, Has.Count.EqualTo(3));
            Assert.That(cut.Find(".dish-effort-icons").GetAttribute("aria-label"), Is.EqualTo("3 - Medium Effort"));
            Assert.That(cut.FindComponents<MudTooltip>().Any(tooltip => tooltip.Instance.Text == "3 - Medium Effort"),
                Is.True);
        }
    }

    [TestCaseSource(typeof(DishRatingCases), nameof(DishRatingCases.HealthRatingRingAngles))]
    public void HealthRating_RendersGradientRingAndPercentageTooltip(int rating, int expectedAngle)
    {
        using var context = new TestContext();
        var cut = RenderDishes(context, new Dish { Name = "Rated dish", HealthRating = rating });
        var ring = cut.Find(".dish-health-rating");
        var style = ring.GetAttribute("style");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(style, Does.Contain($"--health-rating-progress: {rating}%;"));
            Assert.That(style, Does.Contain($"--health-rating-angle: {expectedAngle}deg;"));
            Assert.That(ring.GetAttribute("aria-label"), Is.EqualTo($"Health rating {rating}%"));
            Assert.That(cut.FindComponents<MudTooltip>().Any(tooltip => tooltip.Instance.Text == $"{rating}%"),
                Is.True);
        }
    }

    [Test]
    public void HealthRating_UsesDeterministicDummyValueWhenUnset()
    {
        using var context = new TestContext();
        var cut = RenderDishes(context, new Dish { Id = 1, Name = "Unrated dish" });
        var ring = cut.Find(".dish-health-rating");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ring.GetAttribute("style"), Does.Contain("--health-rating-progress: 37%;"));
            Assert.That(ring.GetAttribute("aria-label"), Is.EqualTo("Health rating 37%"));
            Assert.That(cut.FindComponents<MudTooltip>().Any(tooltip => tooltip.Instance.Text == "37%"), Is.True);
        }
    }

    [Test]
    public void NutritionTags_RendersSelectedTagsAsBadges()
    {
        using var context = new TestContext();
        var dish = DishFactory.Create(name: "Tagged dish",
            nutritionTags: [DishNutritionTag.LowCarb, DishNutritionTag.HighProtein]);
        var cut = RenderDishes(context, dish);

        Assert.That(cut.FindAll("tbody .text-badge").Select(badge => badge.TextContent),
            Is.EqualTo(new[] { "Low Carb", "High Protein" }));
    }

    [Test]
    public void DietAndHealthRating_RenderInRequestedColumns()
    {
        using var context = new TestContext();
        var dish = new Dish
        {
            Name = "Keto dish",
            DietType = [DietType.Vegan, DietType.Keto],
            HealthRating = 8
        };
        var cut = RenderDishes(context, dish);
        var headers = cut.FindAll("thead th").Select(header => header.TextContent.Trim());
        var row = cut.Find("tbody tr");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(headers, Is.EqualTo(new[]
                { "Name", "Diet", "Category", "Nutrition tags", "kcal/Serving", "Effort", "Rating", "Health" }));
            Assert.That(row.QuerySelector("td:nth-child(2) .dish-diet-list"), Is.Not.Null);
            Assert.That(row.QuerySelectorAll("td:nth-child(2) .text-badge").Select(badge => badge.TextContent),
                Is.EqualTo(new[] { "Vegan", "Keto" }));
            Assert.That(row.QuerySelector("td:last-child .dish-health-rating")?.GetAttribute("aria-label"),
                Is.EqualTo("Health rating 8%"));
        }
    }

    private static IRenderedComponent<Dishes> RenderDishes(TestContext context, params Dish[] dishes) =>
        RenderDishes(context, [true, true, false, false], dishes);

    private static IRenderedComponent<Dishes> RenderDishes(TestContext context, bool[] enabledFields,
        params Dish[] dishes)
    {
        var dishService = new Mock<IDishService>(MockBehavior.Strict);
        var settingsService = new Mock<ISettingsService>(MockBehavior.Strict);
        var generator = new Mock<IMealPlanGenerator>(MockBehavior.Strict);
        dishService.Setup(service => service.GetDishesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dishes.ToList());
        settingsService.Setup(service => service.GetMealCountAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(AppSettings.DefaultMealCount);
        settingsService.Setup(service => service.GetSettingsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new AppSettings
            {
                RatingFieldEnabled = [.. enabledFields]
            });
        generator.Setup(service => service.Generate(It.IsAny<IReadOnlyList<Dish>>(), It.IsAny<int>()))
            .Returns((IReadOnlyList<Dish> availableDishes, int count) => availableDishes.Take(count).ToArray());

        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddMudServices();
        context.Services.AddSingleton(new DishStateService());
        context.Services.AddSingleton(new NavigationStateService());
        context.Services.AddSingleton(settingsService.Object);
        context.Services.AddSingleton(new MealPlanService(dishService.Object, settingsService.Object,
            generator.Object));
        context.Services.AddSingleton(Mock.Of<IDialogService>());
        context.RenderComponent<MudPopoverProvider>();
        return context.RenderComponent<Dishes>();
    }
}