using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using MudBlazor;
using TentacleOracle.Components.Base;
using TentacleOracle.Constants;
using TentacleOracle.Enums;
using TentacleOracle.Interfaces;
using TentacleOracle.Models;
using TentacleOracle.Services;

namespace TentacleOracle.Components.Dialog;

public partial class RecipeDialog : LifetimeComponentBase
{
    private const string DropdownChevron =
        "<path d=\"M6 9l6 6 6-6\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.5\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>";

    private readonly List<string> _pendingImageKeys = [];

    private readonly List<string> _pendingPdfKeys = [];

    private string? _dishLoadError;
    private List<Dish> _dishes = [];
    private EditContext _editContext = null!;
    private string? _error;
    private RecipeInput _model = new();
    private string? _recipeNameError;
    private bool _saving;

    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;

    [Inject] private IRecipeService RecipeService { get; set; } = null!;

    [Inject] private IRecipePdfStorage PdfStorage { get; set; } = null!;

    [Inject] private IRecipeImageStorage ImageStorage { get; set; } = null!;

    [Inject] private IDishService DishService { get; set; } = null!;

    [Inject] private RecipeStateService RecipeStateService { get; set; } = null!;

    [Inject] private DishStateService DishStateService { get; set; } = null!;

    [Inject] private IRecipeDishCaloriesSyncService RecipeDishCaloriesSyncService { get; set; } = null!;

    [Inject] private IDialogService DialogService { get; set; } = null!;

    [Inject] private IJSRuntime JsRuntime { get; set; } = null!;

    [Inject] private ILogger<RecipeDialog> Logger { get; set; } = null!;

    [Parameter] public Recipe? RecipeToEdit { get; set; }

    private bool IsEditing => RecipeToEdit != null;

    private static string GetTimestampLabel(RecipeVersionType type) => type switch
    {
        RecipeVersionType.Pdf => "Uploaded",
        RecipeVersionType.Url => "Linked",
        _ => "Created"
    };

    private static string FormatTimestamp(DateTime timestamp) =>
        timestamp.ToLocalTime().ToString(GlobalConstants.DefaultDateFormat, CultureInfo.CurrentCulture);

    protected override async Task OnInitializedAsync()
    {
        await ResetAsync();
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

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (IsDisposed) return;

        try
        {
            await JsRuntime.InvokeVoidAsync("tentacleOracle.autoSizeRecipeVersionTextareas");
        }
        catch (JSDisconnectedException)
        {
            // Expected if the user navigates away while the invocation is in flight.
        }
    }

    private async Task ResetAsync()
    {
        if (IsDisposed || _saving) return;
        await CleanupPendingPdfsAsync();
        await CleanupPendingImagesAsync();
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
                    CreatedAt = version.CreatedAt,
                    LastEditedAt = version.LastEditedAt,
                    Url = version.Url,
                    PdfStorageKey = version.PdfStorageKey,
                    PdfFileName = version.PdfFileName,
                    PdfSizeBytes = version.PdfSizeBytes,
                    Servings = version.Servings,
                    CaloriesPerServing = version.CaloriesPerServing,
                    PreparationTimeMinutes = version.PreparationTimeMinutes,
                    Images = version.Images.Select(image => new RecipeVersionImage
                    {
                        Id = image.Id,
                        StorageKey = image.StorageKey,
                        FileName = image.FileName,
                        Extension = image.Extension,
                        SizeBytes = image.SizeBytes
                    }).ToList(),
                    Ingredients = version.Ingredients,
                    Instructions = version.Instructions
                }).ToList()
            }
            : new RecipeInput();
        _editContext = new EditContext(_model);
        _error = null;
        _recipeNameError = null;
    }

    private void ClearRecipeNameError() => _recipeNameError = null;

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

    private async Task RemoveVersionAsync(RecipeVersionInput version)
    {
        if (IsDisposed || _saving || !_model.Versions.Remove(version)) return;
        if (version.Id == 0 && version.PdfStorageKey is { } storageKey)
        {
            _pendingPdfKeys.Remove(storageKey);
            await DeletePendingPdfAsync(storageKey);
        }

        foreach (var image in version.Images.Where(image => image.Id == 0).ToArray())
        {
            version.Images.Remove(image);
            if (_pendingImageKeys.Remove(image.StorageKey)) await DeletePendingImageAsync(image.StorageKey);
        }

        _editContext = new EditContext(_model);
    }

    private async Task AddPicturesAsync(RecipeVersionInput version, InputFileChangeEventArgs args)
    {
        if (IsDisposed || _saving) return;
        var remainingSlots = LocalRecipeImageStorage.MaxImagesPerVersion - version.Images.Count;
        if (remainingSlots <= 0 || args.FileCount > remainingSlots)
        {
            _error = $"A version can have up to {LocalRecipeImageStorage.MaxImagesPerVersion} pictures.";
            return;
        }

        _saving = true;
        _error = null;
        try
        {
            foreach (var file in args.GetMultipleFiles(remainingSlots))
            {
                var extension = Path.GetExtension(file.Name.Replace('\\', '/')).ToLowerInvariant();
                if (file.Size == 0 || file.Size > LocalRecipeImageStorage.MaxFileSizeBytes)
                {
                    _error = "Pictures must be between 1 byte and 10 MB.";
                    break;
                }

                if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
                {
                    _error = "Please select JPG, PNG, or WebP pictures.";
                    break;
                }

                await using var upload = file.OpenReadStream(LocalRecipeImageStorage.MaxFileSizeBytes, LifetimeToken);
                await using var buffer = new MemoryStream();
                await upload.CopyToAsync(buffer, LifetimeToken);
                var bytes = buffer.ToArray();
                if (!IsValidImage(extension, bytes))
                {
                    _error = $"{file.Name} is not a valid {extension.TrimStart('.').ToUpperInvariant()} image.";
                    break;
                }

                buffer.Position = 0;
                var storageKey = await ImageStorage.StoreAsync(extension, buffer, LifetimeToken);
                _pendingImageKeys.Add(storageKey);
                version.Images.Add(new RecipeVersionImage
                {
                    StorageKey = storageKey,
                    FileName = Path.GetFileName(file.Name.Replace('\\', '/')),
                    Extension = extension,
                    SizeBytes = file.Size
                });
            }

            _editContext = new EditContext(_model);
        }
        catch (OperationCanceledException) when (LifetimeToken.IsCancellationRequested)
        {
            // Expected when closing the dialog or leaving the page.
        }
        catch (Exception exception)
        {
            if (IsDisposed) return;
            Logger.LogError(exception, "Could not upload recipe picture(s) for version {VersionName}.", version.Name);
            _error = "One or more pictures could not be uploaded. Please try again.";
        }
        finally
        {
            if (!IsDisposed) _saving = false;
        }
    }

    private async Task RemoveImageAsync(RecipeVersionInput version, RecipeVersionImage image)
    {
        if (IsDisposed || _saving || !version.Images.Remove(image)) return;
        if (image.Id == 0 && _pendingImageKeys.Remove(image.StorageKey))
            await DeletePendingImageAsync(image.StorageKey);
        _editContext = new EditContext(_model);
    }

    private static bool IsValidImage(string extension, ReadOnlySpan<byte> bytes) => extension switch
    {
        ".jpg" or ".jpeg" => bytes.Length >= 3 && bytes[0] == 0xff && bytes[1] == 0xd8 && bytes[2] == 0xff,
        ".png" => bytes.Length >= 8 &&
                  bytes[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }),
        ".webp" => bytes.Length >= 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes[8..12].SequenceEqual("WEBP"u8),
        _ => false
    };

    private async Task AddPdfAsync(InputFileChangeEventArgs args)
    {
        if (IsDisposed || _saving) return;
        var file = args.File;
        if (!string.Equals(Path.GetExtension(file.Name), ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            _error = "Please select a PDF file.";
            return;
        }

        if (file.Size == 0 || file.Size > LocalRecipePdfStorage.MaxFileSizeBytes)
        {
            _error = "PDF files must be between 1 byte and 20 MB.";
            return;
        }

        _saving = true;
        _error = null;
        try
        {
            await using var upload = file.OpenReadStream(LocalRecipePdfStorage.MaxFileSizeBytes, LifetimeToken);
            await using var buffer = new MemoryStream();
            await upload.CopyToAsync(buffer, LifetimeToken);
            var bytes = buffer.ToArray();
            if (bytes.Length < 5 || !bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8))
            {
                _error = "The selected file does not appear to be a valid PDF.";
                return;
            }

            buffer.Position = 0;
            var storageKey = await PdfStorage.StoreAsync(buffer, LifetimeToken);
            _pendingPdfKeys.Add(storageKey);
            _model.Versions.Add(new RecipeVersionInput
            {
                Name = Path.GetFileNameWithoutExtension(file.Name.Replace('\\', '/')),
                Type = RecipeVersionType.Pdf,
                PdfStorageKey = storageKey,
                PdfFileName = Path.GetFileName(file.Name.Replace('\\', '/')),
                PdfSizeBytes = file.Size
            });
            _editContext = new EditContext(_model);
        }
        catch (OperationCanceledException) when (LifetimeToken.IsCancellationRequested)
        {
            // Expected when closing the dialog or leaving the page.
        }
        catch (Exception exception)
        {
            if (IsDisposed) return;
            Logger.LogError(exception, "Could not upload recipe PDF {FileName}.", file.Name);
            _error = "The PDF could not be uploaded. Please try again.";
        }
        finally
        {
            if (!IsDisposed) _saving = false;
        }
    }

    private async Task CancelAsync()
    {
        if (IsDisposed || _saving) return;
        await CleanupPendingPdfsAsync();
        await CleanupPendingImagesAsync();
        if (!IsDisposed) MudDialog.Cancel();
    }

    private async Task SaveAsync()
    {
        if (IsDisposed || _saving) return;
        _saving = true;
        _error = null;
        _recipeNameError = null;
        try
        {
            var recipe = CreateRecipeFromInput();
            if (await RecipeService.RecipeNameExistsAsync(recipe.Name, recipe.Id > 0 ? recipe.Id : null,
                    LifetimeToken))
            {
                _recipeNameError = "A recipe with this name already exists. Please choose a different name.";
                return;
            }

            if (!await ResolveDishCaloriesMismatchAsync(recipe)) return;

            if (IsEditing)
                await RecipeService.UpdateRecipeAsync(recipe, LifetimeToken);
            else
                await RecipeService.AddRecipeAsync(recipe, LifetimeToken);

            _pendingPdfKeys.Clear();
            _pendingImageKeys.Clear();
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
            PdfStorageKey = version.PdfStorageKey,
            PdfFileName = version.PdfFileName,
            PdfSizeBytes = version.PdfSizeBytes,
            Servings = version.Type == RecipeVersionType.Text ? version.Servings : null,
            CaloriesPerServing = version.Type == RecipeVersionType.Text ? version.CaloriesPerServing : null,
            PreparationTimeMinutes = version.Type == RecipeVersionType.Text ? version.PreparationTimeMinutes : null,
            Images = version.Images.Select(image => new RecipeVersionImage
            {
                Id = image.Id,
                StorageKey = image.StorageKey,
                FileName = image.FileName,
                Extension = image.Extension,
                SizeBytes = image.SizeBytes
            }).ToList(),
            Ingredients = version.Type == RecipeVersionType.Text ? version.Ingredients.Trim() : string.Empty,
            Instructions = version.Type == RecipeVersionType.Text ? version.Instructions.Trim() : string.Empty
        }).ToList()
    };

    private async Task<bool> ResolveDishCaloriesMismatchAsync(Recipe recipe)
    {
        if (recipe.DishId is not { } dishId) return true;

        var linkedDish = _dishes.SingleOrDefault(dish => dish.Id == dishId);
        if (linkedDish is null) return true;

        var options = GetRecipeKcalOptions(recipe);
        if (options.Count == 0) return true;

        var selectedOption = options.Count == 1 ? options[0] : null;

        while (!IsDisposed)
        {
            if (selectedOption is null)
            {
                var preSelectionAction = await ShowKcalDecisionAsync(linkedDish, null,
                    canSelectSource: options.Count > 1,
                    confirmDisabled: true);
                switch (preSelectionAction)
                {
                    case KcalDecisionAction.Cancel:
                        return false;
                    case KcalDecisionAction.KeepSeparate:
                        return true;
                    case KcalDecisionAction.SelectFromVersion:
                        selectedOption = await SelectKcalSourceAsync(options);
                        continue;
                    case KcalDecisionAction.OverwriteDish:
                    default:
                        continue;
                }
            }

            var conflict = await RecipeDishCaloriesSyncService.GetConflictAsync(recipe.DishId, selectedOption.Kcal,
                LifetimeToken);
            if (conflict is null) return true;

            var action = await ShowKcalDecisionAsync(linkedDish, selectedOption, canSelectSource: options.Count > 1,
                confirmDisabled: false);

            switch (action)
            {
                case KcalDecisionAction.Cancel:
                    return false;
                case KcalDecisionAction.KeepSeparate:
                    return true;
                case KcalDecisionAction.SelectFromVersion:
                    selectedOption = await SelectKcalSourceAsync(options);
                    continue;
                case KcalDecisionAction.OverwriteDish:
                    var dishWasUpdated = await RecipeDishCaloriesSyncService.ApplyDecisionAsync(conflict, true,
                        LifetimeToken);
                    if (!dishWasUpdated) return true;

                    var updatedDish = new Dish
                    {
                        Id = linkedDish.Id,
                        Name = linkedDish.Name,
                        Category = linkedDish.Category,
                        Kcal = conflict.RecipeKcal,
                        Effort = linkedDish.Effort,
                        RatingA = linkedDish.RatingA,
                        RatingR = linkedDish.RatingR
                    };
                    var dishIndex = _dishes.FindIndex(dish => dish.Id == updatedDish.Id);
                    if (dishIndex >= 0) _dishes[dishIndex] = updatedDish;
                    DishStateService.NotifyDishUpdated(updatedDish);
                    return true;
                default:
                    return false;
            }
        }

        return false;
    }

    private static List<RecipeKcalOption> GetRecipeKcalOptions(Recipe recipe) => recipe.Versions
        .Where(version => version.Type == RecipeVersionType.Text && version.CaloriesPerServing is not null)
        .Select(version => new RecipeKcalOption(version.Name.Trim(), version.CaloriesPerServing!.Value))
        .GroupBy(option => new { option.VersionName, option.Kcal })
        .Select(group => group.First())
        .ToList();

    private async Task<RecipeKcalOption?> SelectKcalSourceAsync(IReadOnlyList<RecipeKcalOption> options)
    {
        var parameters = new DialogParameters<RecipeKcalSourceDialog>
        {
            { dialog => dialog.Options, options }
        };
        var dialog = await DialogService.ShowAsync<RecipeKcalSourceDialog>("Select kcal from version", parameters,
            new DialogOptions
            {
                NoHeader = true,
                FullWidth = true,
                MaxWidth = MaxWidth.Small,
                BackdropClick = false,
                CloseOnEscapeKey = true
            });
        var result = await dialog.Result.WaitAsync(LifetimeToken);
        return result is { Canceled: false, Data: RecipeKcalOption option } ? option : null;
    }

    private async Task<KcalDecisionAction> ShowKcalDecisionAsync(Dish dish, RecipeKcalOption? selectedOption,
        bool canSelectSource, bool confirmDisabled)
    {
        var selectedLabel = selectedOption is null
            ? "No recipe kcal source selected yet."
            : $"Selected recipe kcal source: '{selectedOption.VersionName}' with {selectedOption.Kcal} kcal.";

        var parameters = new DialogParameters<MessageBoxDialog>
        {
            { dialog => dialog.Type, MessageBoxType.Info },
            {
                dialog => dialog.Text,
                $"Dish '{dish.Name}' currently has {dish.Kcal} kcal. {selectedLabel} Do you want to overwrite dish kcal with recipe kcal?"
            },
            { dialog => dialog.Buttons, MessageBoxButtons.YesNo },
            { dialog => dialog.ConfirmDisabled, confirmDisabled },
            { dialog => dialog.SecondaryLinkText, canSelectSource ? "Select kcal from version" : null }
        };
        var dialog = await DialogService.ShowAsync<MessageBoxDialog>("Calories", parameters, new DialogOptions
        {
            NoHeader = true,
            FullWidth = true,
            MaxWidth = MaxWidth.Small,
            BackdropClick = false,
            CloseOnEscapeKey = true
        });

        var result = await dialog.Result.WaitAsync(LifetimeToken);
        if (result is null || result.Canceled) return KcalDecisionAction.Cancel;
        if (result.Data is bool overwrite)
            return overwrite ? KcalDecisionAction.OverwriteDish : KcalDecisionAction.KeepSeparate;
        if (result.Data is string action && action == MessageBoxDialog.SecondaryActionResult)
            return KcalDecisionAction.SelectFromVersion;
        return KcalDecisionAction.Cancel;
    }

    private async Task CleanupPendingPdfsAsync()
    {
        foreach (var storageKey in _pendingPdfKeys.ToArray())
            await DeletePendingPdfAsync(storageKey);
        _pendingPdfKeys.Clear();
    }

    private async Task CleanupPendingImagesAsync()
    {
        foreach (var storageKey in _pendingImageKeys.ToArray())
            await DeletePendingImageAsync(storageKey);
        _pendingImageKeys.Clear();
    }

    private async Task DeletePendingPdfAsync(string storageKey)
    {
        try
        {
            await PdfStorage.DeleteAsync(storageKey);
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Could not clean up temporary recipe PDF {StorageKey}.", storageKey);
        }
    }

    private async Task DeletePendingImageAsync(string storageKey)
    {
        try
        {
            await ImageStorage.DeleteAsync(storageKey);
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Could not clean up temporary recipe image {StorageKey}.", storageKey);
        }
    }

    public override void Dispose()
    {
        if (IsDisposed) return;
        _ = CleanupPendingPdfsAsync();
        _ = CleanupPendingImagesAsync();
        base.Dispose();
    }

    private enum KcalDecisionAction
    {
        OverwriteDish,
        KeepSeparate,
        SelectFromVersion,
        Cancel
    }

    private sealed class RecipeInput : IValidatableObject
    {
        [Required(ErrorMessage = "Please enter a recipe name.")]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public int? DishId { get; set; }
        public List<RecipeVersionInput> Versions { get; set; } = [];

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Versions.Count == 0)
                yield return new ValidationResult("Add at least one version before saving.", [nameof(Versions)]);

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
                    if (version.Servings is <= 0)
                        yield return new ValidationResult(
                            $"Servings for version {index + 1} must be greater than zero.",
                            [nameof(Versions)]);
                    if (version.CaloriesPerServing is < 0)
                        yield return new ValidationResult($"Calories for version {index + 1} cannot be negative.",
                            [nameof(Versions)]);
                    if (version.PreparationTimeMinutes is < 0)
                        yield return new ValidationResult(
                            $"Preparation time for version {index + 1} cannot be negative.",
                            [nameof(Versions)]);
                }
                else if (version.Type == RecipeVersionType.Pdf)
                {
                    if (string.IsNullOrWhiteSpace(version.PdfStorageKey)
                        || string.IsNullOrWhiteSpace(version.PdfFileName))
                        yield return new ValidationResult($"Select a PDF for version {index + 1}.", [nameof(Versions)]);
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
        public DateTime? CreatedAt { get; set; }
        public DateTime? LastEditedAt { get; set; }
        public string? Url { get; set; }
        public string? PdfStorageKey { get; set; }
        public string? PdfFileName { get; set; }
        public long? PdfSizeBytes { get; set; }
        public int? Servings { get; set; }
        public int? CaloriesPerServing { get; set; }
        public int? PreparationTimeMinutes { get; set; }
        public List<RecipeVersionImage> Images { get; set; } = [];
        public string Ingredients { get; set; } = string.Empty;
        public string Instructions { get; set; } = string.Empty;
    }
}