using Microsoft.AspNetCore.Components;
using MudBlazor;
using TentacleOracle.Extensions;
using TentacleOracle.Models;

namespace TentacleOracle.Components.Dialog;

public partial class RecipePrintOptionsDialog
{
    private readonly HashSet<int> _additionalPictures = [];
    private int? _coverIndex;
    private bool _includeCalories = true;
    private bool _includePageNumbers = true;
    private bool _includePreparationTime = true;
    private bool _includePrintDate;
    private bool _includeServings = true;
    private RecipeVersionImage[] _pictures = [];

    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;

    [Parameter, EditorRequired] public RecipeVersion Version { get; set; } = null!;

    protected override void OnInitialized()
    {
        _pictures = Version.Images.ToArray();
        _coverIndex = _pictures.Length > 0 ? 0 : null;
        _additionalPictures.UnionWith(Enumerable.Range(0, _pictures.Length));
    }

    private void SetAdditionalPicture(int index, bool include)
    {
        if (include)
            _additionalPictures.Add(index);
        else
            _additionalPictures.Remove(index);
    }

    private void Confirm()
    {
        var selection = new Selection(
            _includeServings ? Version.Servings : null,
            _includeCalories ? Version.CaloriesPerServing : null,
            _includePreparationTime ? Version.PreparationTimeMinutes : null,
            _coverIndex is { } coverIndex ? _pictures[coverIndex].GetRecipeImageUrl() : null,
            _pictures.Where((_, index) => index != _coverIndex && _additionalPictures.Contains(index))
                .Select(picture => picture.GetRecipeImageUrl()).ToArray(),
            _includePrintDate,
            _includePageNumbers);

        MudDialog.Close(DialogResult.Ok(selection));
    }

    private void Cancel() => MudDialog.Cancel();

    internal sealed record Selection(
        int? Servings,
        int? CaloriesPerServing,
        int? PreparationTimeMinutes,
        string? FirstImageUrl,
        string[] AdditionalImageUrls,
        bool IncludePrintDate,
        bool IncludePageNumbers);
}