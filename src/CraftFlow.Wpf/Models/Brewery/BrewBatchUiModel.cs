using CraftFlow.SharedKernel.Dtos.Brewery;
using CraftFlow.SharedKernel.Enums.Brewery;

namespace CraftFlow.Wpf.Models.Brewery;

public sealed class BrewBatchUiModel
{
    private const string STAGE_PRIMARY_KEY = "BREW_STAGE_PRIMARY";
    private const string STAGE_CONDITIONING_KEY = "BREW_STAGE_CONDITIONING";
    private const string STAGE_COMPLETED_KEY = "BREW_STAGE_COMPLETED";
    private const string STAGE_DISCARDED_KEY = "BREW_STAGE_DISCARDED";
    private const string EMPTY_VALUE = "—";

    public Guid Id { get; init; }
    public Guid RecipeId { get; init; }
    public string BatchNumber { get; init; } = string.Empty;
    public string RecipeName { get; init; } = string.Empty;
    public decimal PlannedVolumeLiters { get; init; }
    public decimal? OriginalGravityPlato { get; init; }
    public decimal? CurrentGravityPlato { get; init; }
    public decimal? CalculatedAbv { get; init; }
    public decimal? CurrentPh { get; init; }
    public string FermenterInfo { get; init; } = string.Empty;
    public BrewStage Stage { get; init; }
    public int DaysElapsed { get; init; }
    public List<BrewReadingDto> Readings { get; init; } = [];

    public string StageDisplay => Stage switch
    {
        BrewStage.BREWING_AND_PRIMARY => Services.LocalizationService.Get(STAGE_PRIMARY_KEY),
        BrewStage.IN_AGING => Services.LocalizationService.Get(STAGE_CONDITIONING_KEY),
        BrewStage.COMPLETED => Services.LocalizationService.Get(STAGE_COMPLETED_KEY),
        BrewStage.DISCARDED => Services.LocalizationService.Get(STAGE_DISCARDED_KEY),
        _ => Stage.ToString()
    };

    public string GravityDisplay => OriginalGravityPlato.HasValue || CurrentGravityPlato.HasValue
        ? $"{OriginalGravityPlato?.ToString("0.0") ?? EMPTY_VALUE} → {CurrentGravityPlato?.ToString("0.0") ?? EMPTY_VALUE}°P"
        : EMPTY_VALUE;

    public string AbvDisplay => CalculatedAbv.HasValue ? $"{CalculatedAbv.Value:0.0}%" : EMPTY_VALUE;
    public string PhDisplay => CurrentPh.HasValue ? $"{CurrentPh.Value:0.00}" : EMPTY_VALUE;
    public bool IsConditioning => Stage == BrewStage.IN_AGING;
}