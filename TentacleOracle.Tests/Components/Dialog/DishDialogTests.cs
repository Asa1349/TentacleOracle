using Bunit;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using TentacleOracle.BusinessLogic;
using TentacleOracle.Components.Dialog;
using TentacleOracle.Enums;
using TentacleOracle.Interfaces;
using TentacleOracle.Models;
using TentacleOracle.Services;
using TentacleOracle.Tests.TestData;
using TestContext = Bunit.TestContext;

namespace TentacleOracle.Tests.Components.Dialog;

[TestFixture]
public sealed class DishDialogTests
{
    [Test]
    public async Task EditingWithTwoVisibleRatings_PreservesHiddenRatingsAndNamesWhenRestoringFour()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var dishes = new DishService(database.ContextFactory);
        var settings = new SettingsService(database.ContextFactory);
        var ratingNames = new[] { "Mama", "Papa", "Kind 1", "Kind 2" };
        await settings.SaveSettingsAsync(new AppSettings
        {
            RatingNames = [.. ratingNames],
            RatingFieldEnabled = [true, true, true, true]
        });
        var dish = new Dish
        {
            Name = "Soup",
            Ratings = [1, 2, 4, 5],
            NutritionTags = [DishNutritionTag.LowCarb, DishNutritionTag.HighProtein],
            DietType = [DietType.Vegan]
        };
        await dishes.AddDishAsync(dish);

        using var context = new TestContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddMudServices();
        context.Services.AddSingleton<IDishService>(dishes);
        context.Services.AddSingleton<ISettingsService>(settings);
        context.RenderComponent<MudPopoverProvider>();
        var cut = context.RenderComponent<MudDialogProvider>();
        var dialogs = context.Services.GetRequiredService<IDialogService>();

        var initialDialog = await ShowDishAsync(dish);
        AssertVisibleRatings(ratingNames, 1, 2, 4, 5);
        Assert.That(cut.FindAll("input[id^='dish-nutrition-tag-']:checked"),
            Has.Count.EqualTo(2));
        Assert.That(cut.Find("#dish-diet-type-1").HasAttribute("checked"), Is.True);
        await cut.InvokeAsync(() => initialDialog.Close());

        var currentSettings = await settings.GetSettingsAsync();
        currentSettings.RatingFieldEnabled = [true, true, false, false];
        await settings.SaveSettingsAsync(currentSettings);
        await ShowDishAsync((await dishes.GetDishesAsync()).Single());
        AssertVisibleRatings(ratingNames[..2], 1, 2);
        cut.Find("#dish-name").Change("Tomato soup");
        cut.Find("#dish-nutrition-tag-1").Change(false);
        cut.Find("#dish-nutrition-tag-3").Change(true);
        cut.Find("#dish-diet-type-1").Change(false);
        cut.Find("#dish-diet-type-2").Change(true);
        var secondRating = cut.FindComponents<MudSelect<DishRating>>()[1];
        await cut.InvokeAsync(() => secondRating.Instance.ValueChanged.InvokeAsync((DishRating)3));
        cut.Find("form").Submit();
        cut.WaitForAssertion(() => Assert.That(cut.FindAll(".dish-dialog"), Is.Empty));

        var savedDish = (await dishes.GetDishesAsync()).Single();
        currentSettings = await settings.GetSettingsAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(savedDish.Name, Is.EqualTo("Tomato soup"));
            Assert.That(savedDish.Ratings, Is.EqualTo(new[] { 1, 3, 4, 5 }));
            Assert.That(savedDish.NutritionTags,
                Is.EqualTo(new[] { DishNutritionTag.HighProtein, DishNutritionTag.LowFat }));
            Assert.That(savedDish.DietType, Is.EqualTo(new[] { DietType.Vegetarian }));
            Assert.That(savedDish.GetAverageStarRating(currentSettings.RatingFieldEnabled), Is.EqualTo(4));
        }

        currentSettings.RatingFieldEnabled = [true, true, true, true];
        await settings.SaveSettingsAsync(currentSettings);
        await ShowDishAsync(savedDish);
        AssertVisibleRatings(ratingNames, 1, 3, 4, 5);
        Assert.That(savedDish.GetAverageStarRating((await settings.GetSettingsAsync()).RatingFieldEnabled),
            Is.EqualTo(2.75));

        Task<IDialogReference> ShowDishAsync(Dish dishToEdit) => cut.InvokeAsync(() =>
            dialogs.ShowAsync<DishDialog>("Edit Dish", new DialogParameters<DishDialog>
            {
                { dialog => dialog.DishToEdit, dishToEdit }
            }));

        void AssertVisibleRatings(string[] expectedNames, params int[] expectedRatings) => cut.WaitForAssertion(() =>
        {
            Assert.That(cut.FindAll(".ratings-column label").Select(label => label.TextContent),
                Is.EqualTo(expectedNames));
            Assert.That(cut.FindComponents<MudSelect<DishRating>>().Select(select => (int)select.Instance.Value),
                Is.EqualTo(expectedRatings));
        });
    }
}