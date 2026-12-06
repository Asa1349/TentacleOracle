using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using TentacleOracle.Components.Pages;
using TentacleOracle.Models;
using TentacleOracle.Services;
using TestContext = Bunit.TestContext;

namespace TentacleOracle.Tests.Components.Pages;

[TestFixture]
public sealed class RecipesTests
{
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
        var recipe = new Recipe
        {
            Id = 1,
            Name = "Chocolate cake",
            Versions = [version]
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
            Assert.That(cut.Find(".recipe-version-link").TextContent, Is.EqualTo("Family version"));
            Assert.That(recipeState.SelectedRecipe, Is.SameAs(recipe));
            Assert.That(cut.Find("tbody tr").ClassList, Does.Contain("selected"));
        }
    }
}