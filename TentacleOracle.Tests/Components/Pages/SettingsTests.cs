using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TentacleOracle.Components.Pages;
using TentacleOracle.Interfaces;
using TentacleOracle.Models;
using TentacleOracle.Services;
using TestContext = Bunit.TestContext;

namespace TentacleOracle.Tests.Components.Pages;

[TestFixture]
public sealed class SettingsTests
{
    [SetUp]
    public void SetUp()
    {
        _context = new TestContext();
        _settingsService = new Mock<ISettingsService>(MockBehavior.Strict);
        _settingsState = new SettingsStateService();

        _settingsService.Setup(service => service.GetSettingsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new AppSettings());
        _settingsService.Setup(service =>
                service.SaveSettingsAsync(It.IsAny<AppSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _context.Services.AddSingleton(_settingsService.Object);
        _context.Services.AddSingleton(_settingsState);
        _context.Services.AddSingleton<NavigationStateService>();
    }

    [TearDown]
    public void TearDown() => _context.Dispose();

    private TestContext _context = null!;
    private Mock<ISettingsService> _settingsService = null!;
    private SettingsStateService _settingsState = null!;

    [Test]
    public void Render_LoadsPersistedMealCount()
    {
        _settingsService.Setup(service => service.GetSettingsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new AppSettings { MealCount = 12 });

        var cut = _context.RenderComponent<Settings>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cut.Find("#meal-count").GetAttribute("value"), Is.EqualTo("12"));
            Assert.That(cut.Find("#meal-count").HasAttribute("disabled"), Is.False);
            Assert.That(cut.Markup, Does.Contain("Choose 1–28 meals."));
            Assert.That(cut.FindAll("#rating-field-count"), Is.Empty);
            Assert.That(cut.Find("#rating-name-1").GetAttribute("placeholder"), Is.EqualTo("Rating A"));
            Assert.That(cut.Find("#rating-name-4").GetAttribute("placeholder"), Is.EqualTo("Rating D"));
            Assert.That(cut.Find("#rating-enabled-1").HasAttribute("checked"), Is.True);
            Assert.That(cut.Find("#rating-enabled-3").HasAttribute("checked"), Is.False);
        }
    }

    [Test]
    public async Task SaveRequest_ValidInput_PersistsValueAndShowsSuccess()
    {
        var cut = _context.RenderComponent<Settings>();
        cut.Find("#meal-count").Change("14");
        cut.Find("#rating-name-1").Change("Rating Mama");
        cut.Find("#rating-name-4").Change("Kind 2");
        cut.Find("#rating-enabled-3").Change(true);
        cut.Find("#rating-enabled-4").Change(true);

        await cut.InvokeAsync(() => _settingsState.RequestSaveAsync());

        _settingsService.Verify<Task>(service => service.SaveSettingsAsync(It.Is<AppSettings>(settings =>
                settings.MealCount == 14 &&
                settings.RatingFieldEnabled.SequenceEqual(new[] { true, true, true, true }) &&
                settings.RatingNames.SequenceEqual(new[] { "Rating Mama", "Rating B", "Rating C", "Kind 2" })),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(cut.Find("[role='status']").TextContent, Is.EqualTo("Settings saved."));
    }

    [Test]
    public async Task SaveRequest_InvalidInput_DoesNotPersistAndShowsValidationMessage()
    {
        var cut = _context.RenderComponent<Settings>();
        cut.Find("#meal-count").Change("29");

        await cut.InvokeAsync(() => _settingsState.RequestSaveAsync());

        _settingsService.Verify(
            service => service.SaveSettingsAsync(It.IsAny<AppSettings>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.That(cut.Markup, Does.Contain("Please enter a whole number between 1 and 28."));
    }

    [Test]
    public async Task SaveRequest_EmptyActiveRatingName_DoesNotPersistAndShowsValidationMessage()
    {
        var cut = _context.RenderComponent<Settings>();
        cut.Find("#rating-name-1").Change(string.Empty);

        await cut.InvokeAsync(() => _settingsState.RequestSaveAsync());

        _settingsService.Verify(
            service => service.SaveSettingsAsync(It.IsAny<AppSettings>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.That(cut.Markup,
            Does.Contain($"Field 1 name must contain 1 to {AppSettings.RatingNameMaxLength} characters."));
    }

    [Test]
    public async Task SaveRequest_EmptyInactiveRatingName_IsAllowed()
    {
        var cut = _context.RenderComponent<Settings>();
        cut.Find("#rating-name-3").Change(string.Empty);

        await cut.InvokeAsync(() => _settingsState.RequestSaveAsync());

        _settingsService.Verify<Task>(service => service.SaveSettingsAsync(It.Is<AppSettings>(settings =>
                settings.RatingNames[2] == string.Empty && !settings.RatingFieldEnabled[2]),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(cut.Find("[role='status']").TextContent, Is.EqualTo("Settings saved."));
    }

    [Test]
    public async Task SaveRequest_DisablesEveryRatingField_DoesNotPersist()
    {
        var cut = _context.RenderComponent<Settings>();
        for (var index = 1; index <= AppSettings.MaximumRatingFieldCount; index++)
            cut.Find($"#rating-enabled-{index}").Change(false);

        await cut.InvokeAsync(() => _settingsState.RequestSaveAsync());

        _settingsService.Verify(
            service => service.SaveSettingsAsync(It.IsAny<AppSettings>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.That(cut.Markup, Does.Contain("Enable at least one rating field."));
    }

    [Test]
    public async Task ResetRequest_RestoresPersistedValue()
    {
        _settingsService.Setup(service => service.GetSettingsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new AppSettings
                { MealCount = 9, RatingNames = ["Mama", "Rating B", "Rating C", "Rating D"] });
        var cut = _context.RenderComponent<Settings>();
        cut.Find("#meal-count").Change("14");
        cut.Find("#rating-name-1").Change("Papa");

        await cut.InvokeAsync(() => _settingsState.RequestResetAsync());

        Assert.That(cut.Find("#meal-count").GetAttribute("value"), Is.EqualTo("9"));
        Assert.That(cut.Find("#rating-name-1").GetAttribute("value"), Is.EqualTo("Mama"));
        _settingsService.Verify(service => service.GetSettingsAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Test]
    public void LoadFailure_ShowsReloadGuidanceAndDisablesInput()
    {
        _settingsService.Setup(service => service.GetSettingsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Database unavailable"));

        var cut = _context.RenderComponent<Settings>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cut.Find("[role='alert']").TextContent,
                Is.EqualTo("Settings could not be loaded. Please reload the page."));
            Assert.That(cut.Find("#meal-count").HasAttribute("disabled"), Is.True);
        }
    }

    [Test]
    public async Task SaveFailure_ShowsReloadGuidance()
    {
        _settingsService.Setup(service =>
                service.SaveSettingsAsync(It.IsAny<AppSettings>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Database unavailable"));
        var cut = _context.RenderComponent<Settings>();
        cut.Find("#meal-count").Change("10");

        await cut.InvokeAsync(() => _settingsState.RequestSaveAsync());

        Assert.That(cut.Find("[role='alert']").TextContent,
            Is.EqualTo("Settings could not be saved. Please reload the page."));
    }
}