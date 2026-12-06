using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using TentacleOracle.Components.Base;
using TentacleOracle.Enums;
using TentacleOracle.Models;
using TentacleOracle.Services;

namespace TentacleOracle.Components.Dialog;

public partial class RecipeDialog : LifetimeComponentBase
{
    private const string DropdownChevron =
        "<path d=\"M6 9l6 6 6-6\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.5\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>";

    private string? _dishLoadError;
    private List<Dish> _dishes = [];
    private EditContext _editContext = null!;
    private string? _error;
    private RecipeInput _model = new();
    private bool _saving;

    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;

    [Inject] private IRecipeService RecipeService { get; set; } = null!;

    [Inject] private IDishService DishService { get; set; } = null!;

    [Inject] private RecipeStateService RecipeStateService { get; set; } = null!;

    [Inject] private ILogger<RecipeDialog> Logger { get; set; } = null!;

    [Parameter] public Recipe? RecipeToEdit { get; set; }

    private bool IsEditing => RecipeToEdit != null;

    protected override async Task OnInitializedAsync()
    {
        Reset();
        try
        {
            _dishes = await DishService.GetDishesAsync(LifetimeToken);
        }
        catch (OperationCanceledException) when (LifetimeToken.IsCancellationRequested)
        {
            // Expected when closing the dialog.
        }
        catch (Exception exception)
        {
            if (IsDisposed) return;
            Logger.LogError(exception, "Could not load dishes for the recipe editor.");
            _dishLoadError = "Dishes could not be loaded. Save the recipe without a linked dish or reload the page.";
        }
    }

    private void Reset()
    {
        if (IsDisposed || _saving) return;
        _model = RecipeToEdit is { } recipe
            ? new RecipeInput
            {
                Name = recipe.Name,
                DishId = recipe.DishId,
                Versions = recipe.Versions.Select(version => new RecipeVersionInput
                {
                    Id = version.Id,
                    Name = version.Name,
                    Type = version.Type,
                    Url = version.Url,
                    Ingredients = version.Ingredients,
                    Instructions = version.Instructions
                }).ToList()
            }
            : new RecipeInput();
        if (_model.Versions.Count == 0) _model.Versions.Add(new RecipeVersionInput());
        _editContext = new EditContext(_model);
        _error = null;
    }

    private void AddVersion()
    {
        if (IsDisposed || _saving) return;
        _model.Versions.Add(new RecipeVersionInput { Name = $"Version {_model.Versions.Count + 1}" });
        _editContext = new EditContext(_model);
    }

    private void AddUrl()
    {
        if (IsDisposed || _saving) return;
        _model.Versions.Add(new RecipeVersionInput
        {
            Name = $"Version {_model.Versions.Count + 1}",
            Type = RecipeVersionType.Url
        });
        _editContext = new EditContext(_model);
    }

    private void RemoveVersion(RecipeVersionInput version)
    {
        if (IsDisposed || _saving || _model.Versions.Count <= 1) return;
        _model.Versions.Remove(version);
        _editContext = new EditContext(_model);
    }

    private void AddPicture(RecipeVersionInput version)
    {
        if (IsDisposed || _saving) return;
    }

    private void Cancel()
    {
        if (!IsDisposed && !_saving) MudDialog.Cancel();
    }

    private async Task SaveAsync()
    {
        if (IsDisposed || _saving) return;
        _saving = true;
        _error = null;
        try
        {
            var recipe = CreateRecipeFromInput();
            if (IsEditing)
                await RecipeService.UpdateRecipeAsync(recipe, LifetimeToken);
            else
                await RecipeService.AddRecipeAsync(recipe, LifetimeToken);

            await RecipeStateService.NotifyRecipesChangedAsync();
            if (!IsDisposed) MudDialog.Close(DialogResult.Ok(recipe));
        }
        catch (OperationCanceledException) when (LifetimeToken.IsCancellationRequested)
        {
            // Expected when closing the dialog or leaving the page.
        }
        catch (Exception exception)
        {
            if (IsDisposed) return;
            Logger.LogError(exception, "Could not save recipe {RecipeId} (editing: {IsEditing}).",
                RecipeToEdit?.Id, IsEditing);
            _error = "The recipe could not be saved. Please reload the page.";
        }
        finally
        {
            if (!IsDisposed) _saving = false;
        }
    }

    private Recipe CreateRecipeFromInput() => new()
    {
        Id = RecipeToEdit?.Id ?? 0,
        Name = _model.Name.Trim(),
        DishId = _model.DishId,
        Versions = _model.Versions.Select(version => new RecipeVersion
        {
            Id = version.Id,
            Name = version.Name.Trim(),
            Type = version.Type,
            Url = string.IsNullOrWhiteSpace(version.Url) ? null : version.Url.Trim(),
            Ingredients = version.Type == RecipeVersionType.Text ? version.Ingredients.Trim() : string.Empty,
            Instructions = version.Type == RecipeVersionType.Text ? version.Instructions.Trim() : string.Empty
        }).ToList()
    };

    private sealed class RecipeInput : IValidatableObject
    {
        [Required(ErrorMessage = "Please enter a recipe name.")]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public int? DishId { get; set; }
        public List<RecipeVersionInput> Versions { get; set; } = [new()];

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Versions.Count == 0)
                yield return new ValidationResult("Add at least one text version.", [nameof(Versions)]);

            for (var index = 0; index < Versions.Count; index++)
            {
                var version = Versions[index];
                if (string.IsNullOrWhiteSpace(version.Name))
                    yield return new ValidationResult($"Enter a name for version {index + 1}.", [nameof(Versions)]);
                else if (version.Name.Length > 100)
                    yield return new ValidationResult($"Version {index + 1} name must be at most 100 characters.",
                        [nameof(Versions)]);

                if (version.Type == RecipeVersionType.Url)
                {
                    if (version.Url?.Length > 2048
                        || !Uri.TryCreate(version.Url, UriKind.Absolute, out var uri)
                        || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                        yield return new ValidationResult($"Enter a valid http or https URL for version {index + 1}.",
                            [nameof(Versions)]);
                }
                else if (version.Type == RecipeVersionType.Text)
                {
                    if (string.IsNullOrWhiteSpace(version.Ingredients))
                        yield return new ValidationResult($"Enter ingredients for version {index + 1}.",
                            [nameof(Versions)]);
                    if (string.IsNullOrWhiteSpace(version.Instructions))
                        yield return new ValidationResult($"Enter instructions for version {index + 1}.",
                            [nameof(Versions)]);
                }
                else
                {
                    yield return new ValidationResult($"Version {index + 1} has an unsupported type.",
                        [nameof(Versions)]);
                }
            }
        }
    }

    private sealed class RecipeVersionInput
    {
        public int Id { get; set; }
        public string Name { get; set; } = "Standard";
        public RecipeVersionType Type { get; set; }
        public string? Url { get; set; }
        public string Ingredients { get; set; } = string.Empty;
        public string Instructions { get; set; } = string.Empty;
    }
}