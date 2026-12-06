using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using TentacleOracle.Components.Base;
using TentacleOracle.Constants;
using TentacleOracle.Enums;
using TentacleOracle.Models;
using TentacleOracle.Services;

namespace TentacleOracle.Components.Dialog;

public partial class RecipeDialog : LifetimeComponentBase
{
    private const string DropdownChevron =
        "<path d=\"M6 9l6 6 6-6\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.5\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>";

    private readonly List<string> _pendingPdfKeys = [];

    private string? _dishLoadError;
    private List<Dish> _dishes = [];
    private EditContext _editContext = null!;
    private string? _error;
    private RecipeInput _model = new();
    private bool _saving;

    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;

    [Inject] private IRecipeService RecipeService { get; set; } = null!;

    [Inject] private IRecipePdfStorage PdfStorage { get; set; } = null!;

    [Inject] private IDishService DishService { get; set; } = null!;

    [Inject] private RecipeStateService RecipeStateService { get; set; } = null!;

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

    private async Task ResetAsync()
    {
        if (IsDisposed || _saving) return;
        await CleanupPendingPdfsAsync();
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
                    Ingredients = version.Ingredients,
                    Instructions = version.Instructions
                }).ToList()
            }
            : new RecipeInput();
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

    private async Task RemoveVersionAsync(RecipeVersionInput version)
    {
        if (IsDisposed || _saving || !_model.Versions.Remove(version)) return;
        if (version.Id == 0 && version.PdfStorageKey is { } storageKey)
        {
            _pendingPdfKeys.Remove(storageKey);
            await DeletePendingPdfAsync(storageKey);
        }

        _editContext = new EditContext(_model);
    }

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
        if (!IsDisposed) MudDialog.Cancel();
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

            _pendingPdfKeys.Clear();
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
            Ingredients = version.Type == RecipeVersionType.Text ? version.Ingredients.Trim() : string.Empty,
            Instructions = version.Type == RecipeVersionType.Text ? version.Instructions.Trim() : string.Empty
        }).ToList()
    };

    private async Task CleanupPendingPdfsAsync()
    {
        foreach (var storageKey in _pendingPdfKeys.ToArray())
            await DeletePendingPdfAsync(storageKey);
        _pendingPdfKeys.Clear();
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

    public override void Dispose()
    {
        if (IsDisposed) return;
        _ = CleanupPendingPdfsAsync();
        base.Dispose();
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
        public string Ingredients { get; set; } = string.Empty;
        public string Instructions { get; set; } = string.Empty;
    }
}