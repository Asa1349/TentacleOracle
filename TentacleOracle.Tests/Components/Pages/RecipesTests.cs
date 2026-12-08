using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using TentacleOracle.Components.Pages;
using TentacleOracle.Enums;
using TentacleOracle.Interfaces;
using TentacleOracle.Models;
using TentacleOracle.Services;
using TestContext = Bunit.TestContext;

namespace TentacleOracle.Tests.Components.Pages;

[TestFixture]
public sealed class RecipesTests
{
    [Test]
    public async Task RecipesChanged_RendersNewRecipeWithoutPageReload()
    {
        using var context = new TestContext();
        var recipe = new Recipe
        {
            Id = 1,
            Name = "New recipe",
            Versions =
            [
                new RecipeVersion
                {
                    Id = 1,
                    Name = "Standard",
                    Ingredients = "Flour",
                    Instructions = "Bake"
                }
            ]
        };
        var recipeService = new Mock<IRecipeService>(MockBehavior.Strict);
        recipeService.SetupSequence(service => service.GetRecipesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([])
            .ReturnsAsync([recipe]);
        var recipeState = new RecipeStateService();
        context.Services.AddSingleton(new NavigationStateService());
        context.Services.AddSingleton(recipeState);
        context.Services.AddSingleton(recipeService.Object);
        context.Services.AddSingleton(Mock.Of<IDialogService>());
        var cut = context.RenderComponent<Recipes>();

        Assert.That(cut.Markup, Does.Contain("No recipes found."));

        await cut.InvokeAsync(recipeState.NotifyRecipesChangedAsync);

        Assert.That(cut.Markup, Does.Contain("New recipe"));
    }

    [Test]
    public async Task RecipesPage_RendersVersionsAndSelectsRecipe()
    {
        using var context = new TestContext();
        var version = new RecipeVersion
        {
            Id = 1,
            Name = "Family version",
            Ingredients = "Flour",
            Instructions = "Bake"
        };
        var urlVersion = new RecipeVersion
        {
            Id = 2,
            Type = RecipeVersionType.Url,
            Name = "Chefkoch",
            Url = "www.example.com/recipe"
        };
        var recipe = new Recipe
        {
            Id = 1,
            Name = "Chocolate cake",
            Versions = [version, urlVersion]
        };
        var recipeService = new Mock<IRecipeService>(MockBehavior.Strict);
        recipeService.Setup(service => service.GetRecipesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([recipe]);
        var recipeState = new RecipeStateService();

        context.Services.AddSingleton(new NavigationStateService());
        context.Services.AddSingleton(recipeState);
        context.Services.AddSingleton(recipeService.Object);
        context.Services.AddSingleton(Mock.Of<IDialogService>());
        var cut = context.RenderComponent<Recipes>();

        await cut.Find("tbody tr").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cut.Find("tbody tr").TextContent, Does.Contain("Chocolate cake"));
            Assert.That(cut.Find("button.recipe-version-link").TextContent, Is.EqualTo("Family version"));
            Assert.That(cut.Find("a.recipe-version-link").GetAttribute("href"),
                Is.EqualTo("https://www.example.com/recipe"));
            Assert.That(cut.Find("a.recipe-version-link").GetAttribute("target"), Is.EqualTo("_blank"));
            Assert.That(cut.Find("a.recipe-version-link").GetAttribute("rel"), Is.EqualTo("noopener noreferrer"));
            Assert.That(recipeState.SelectedRecipe, Is.SameAs(recipe));
            Assert.That(cut.Find("tbody tr").ClassList, Does.Contain("selected"));
        }
    }
}