using System.ComponentModel.DataAnnotations;
using TentacleOracle.Constants;
using TentacleOracle.Enums;

namespace TentacleOracle.Components.Dialog.Models;

internal sealed class RecipeInput : IValidatableObject
{
    [Required(ErrorMessage = "Please enter a recipe name.")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public int? DishId { get; set; }
    public List<RecipeVersionInput> Versions { get; init; } = [];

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
                else if (version.Ingredients.Length > GlobalConstants.MaxRecipeIngredientsLength)
                    yield return new ValidationResult(
                        $"Ingredients for version {index + 1} must be at most {GlobalConstants.MaxRecipeIngredientsLength} characters.",
                        [nameof(Versions)]);
                if (string.IsNullOrWhiteSpace(version.Instructions))
                    yield return new ValidationResult($"Enter instructions for version {index + 1}.",
                        [nameof(Versions)]);
                else if (version.Instructions.Length > GlobalConstants.MaxRecipeInstructionsLength)
                    yield return new ValidationResult(
                        $"Instructions for version {index + 1} must be at most {GlobalConstants.MaxRecipeInstructionsLength} characters.",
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