using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using TentacleOracle.BusinessLogic;
using TentacleOracle.Components.Base;
using TentacleOracle.Enums;
using TentacleOracle.Extensions;
using TentacleOracle.Interfaces;
using TentacleOracle.Models;

namespace TentacleOracle.Components.Dialog;

public partial class DishDialog : LifetimeComponentBase
{
    private static readonly DishRating[] RatingOptions = Enum.GetValues<DishRating>()
        .OrderByDescending(rating => rating == DishRating.None)
        .ThenByDescending(rating => rating.GetStarRating())
        .ToArray();

    private static readonly DishNutritionTag[] NutritionTagOptions = Enum.GetValues<DishNutritionTag>();
    private static readonly DietType[] DietTypeOptions = Enum.GetValues<DietType>();

    private int[]? _activeRatingSlots;

    private EditContext _editContext = null!;
    private string? _error;
    private DishInput _model = new();
    private string?[]? _ratingNames;
    private string? _ratingSettingsError;
    private bool _saving;

    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;

    [Inject] private IDishService DishService { get; set; } = null!;

    [Inject] private ISettingsService SettingsService { get; set; } = null!;

    [Inject] private ILogger<DishDialog> Logger { get; set; } = null!;

    [Parameter] public IReadOnlyList<string> Categories { get; set; } = [];

    [Parameter] public Dish? DishToEdit { get; set; }

    private bool IsEditing => DishToEdit != null;

    private static string FormatRatingOption(DishRating rating) => rating.GetStarRating() is { } stars
        ? $"{stars:0} ★ – {rating.GetDisplayName()}"
        : rating.GetDisplayName();

    protected override async Task OnInitializedAsync()
    {
        Reset();
        try
        {
            var settings = await SettingsService.GetSettingsAsync(LifetimeToken);
            if (IsDisposed) return;
            _ratingNames = settings.RatingNames.ToArray();
            _activeRatingSlots = settings.RatingFieldEnabled
                .Select((enabled, index) => (enabled, index))
                .Where(field => field.enabled)
                .Select(field => field.index)
                .ToArray();
            EnsureVisibleRatingSlots();
        }
        catch (OperationCanceledException) when (LifetimeToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            if (IsDisposed) return;
            Logger.LogError(exception, "Could not load dish rating settings.");
            _ratingSettingsError = "Rating settings could not be loaded. Please reopen the dialog.";
        }
    }

    private Task<IEnumerable<string>> SearchCategoriesAsync(string? searchText, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var search = searchText?.Trim();
        var matches = string.IsNullOrEmpty(search)
            ? Categories
            : Categories.Where(category => category.Contains(search, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(matches);
    }

    private void Reset()
    {
        if (IsDisposed || _saving) return;
        _model = DishToEdit is { } dish
            ? new DishInput
            {
                Name = dish.Name,
                Category = dish.Category,
                Kcal = dish.Kcal,
                Effort = (DishEffort)dish.Effort,
                Ratings = dish.Ratings.Select(rating => (DishRating)rating).ToList(),
                NutritionTagsSelected = NutritionTagOptions
                    .Select(tag => dish.NutritionTags.Contains(tag))
                    .ToArray(),
                DietTypesSelected = DietTypeOptions
                    .Select(type => dish.DietType.Contains(type))
                    .ToArray()
            }
            : new DishInput();
        EnsureVisibleRatingSlots();
        _editContext = new EditContext(_model);
        _error = null;
    }

    private void EnsureVisibleRatingSlots()
    {
        while (_model.Ratings.Count < (_ratingNames?.Length ?? AppSettings.MaximumRatingFieldCount))
            _model.Ratings.Add(DishRating.None);
    }

    private void Cancel()
    {
        if (!IsDisposed && !_saving) MudDialog.Cancel();
    }

    private async Task SaveAsync()
    {
        if (IsDisposed || _saving || _ratingNames is null || _activeRatingSlots is null) return;
        _saving = true;
        _error = null;

        try
        {
            var dish = CreateDishFromInput();
            if (await TrySaveDishAsync(dish) && !IsDisposed)
                MudDialog.Close(DialogResult.Ok(dish));
        }
        finally
        {
            if (!IsDisposed) _saving = false;
        }
    }

    private Dish CreateDishFromInput() => new()
    {
        Id = DishToEdit?.Id ?? 0,
        Name = _model.Name.Trim(),
        Category = _model.Category.Trim(),
        Kcal = _model.Kcal,
        Effort = (int)_model.Effort,
        Ratings = _model.Ratings.Select(rating => (int)rating).ToArray(),
        NutritionTags = NutritionTagOptions
            .Where((_, index) => _model.NutritionTagsSelected[index])
            .ToArray(),
        DietType = DietTypeOptions
            .Where((_, index) => _model.DietTypesSelected[index])
            .ToArray()
    };

    private async Task<bool> TrySaveDishAsync(Dish dish)
    {
        try
        {
            if (IsEditing)
                await DishService.UpdateDishAsync(dish, LifetimeToken);
            else
                await DishService.AddDishAsync(dish, LifetimeToken);
            return true;
        }
        catch (OperationCanceledException) when (LifetimeToken.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception exception)
        {
            if (IsDisposed) return false;
            Logger.LogError(exception, "Could not save dish {DishId} (editing: {IsEditing}).", dish.Id, IsEditing);
            _error = "The dish could not be saved. Please try again.";
            return false;
        }
    }

    private sealed class DishInput
    {
        [Required(ErrorMessage = "Please enter a name.")]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(100)] public string Category { get; set; } = string.Empty;

        [Range(0, int.MaxValue, ErrorMessage = "Calories cannot be negative.")]
        public int Kcal { get; set; }

        [EnumDataType(typeof(DishEffort))] public DishEffort Effort { get; set; }

        public List<DishRating> Ratings { get; init; } = [];

        public bool[] NutritionTagsSelected { get; init; } = new bool[Enum.GetValues<DishNutritionTag>().Length];

        public bool[] DietTypesSelected { get; init; } = new bool[Enum.GetValues<DietType>().Length];
    }
}