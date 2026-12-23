using CraftFlow.SharedKernel.Dtos.MeatProcessing;
using CraftFlow.SharedKernel.Enums.MeatProcessing;

namespace CraftFlow.Wpf.Models.MeatProcessing;

public sealed class MeatBatchUiModel
{
    private const string STAGE_CURING_KEY = "MEAT_STAGE_CURING";
    private const string STAGE_AGING_KEY = "MEAT_STAGE_AGING";
    private const string STAGE_COMPLETED_KEY = "MEAT_STAGE_COMPLETED";
    private const string STAGE_DISCARDED_KEY = "MEAT_STAGE_DISCARDED";
    private const string EMPTY_VALUE = "—";

    public Guid Id { get; init; }
    public Guid RecipeId { get; init; }
    public string BatchNumber { get; init; } = string.Empty;
    public string RecipeName { get; init; } = string.Empty;
    public decimal RawMeatWeightKg { get; init; }
    public decimal? CurrentWeightKg { get; init; }
    public decimal? ShrinkagePercentage { get; init; }
    public string ChamberOrHookInfo { get; init; } = string.Empty;
    public MeatBatchStage Stage { get; init; }
    public DateTime StartedAt { get; init; }
    public IReadOnlyList<MeatReadingDto> Readings { get; init; } = [];

    public int DaysElapsed => Math.Max(0, (int)(DateTime.UtcNow - StartedAt).TotalDays);

    public string ShrinkageDisplay => ShrinkagePercentage.HasValue
        ? $"{ShrinkagePercentage.Value:0.#}%"
        : EMPTY_VALUE;

    public string WeightDisplay => CurrentWeightKg.HasValue
        ? $"{CurrentWeightKg.Value:0.##} / {RawMeatWeightKg:0.##}"
        : $"{RawMeatWeightKg:0.##}";

    public string StageDisplay => Stage switch
    {
        MeatBatchStage.CURING_SALTING => Services.LocalizationService.Get(STAGE_CURING_KEY),
        MeatBatchStage.IN_AGING => Services.LocalizationService.Get(STAGE_AGING_KEY),
        MeatBatchStage.COMPLETED => Services.LocalizationService.Get(STAGE_COMPLETED_KEY),
        MeatBatchStage.DISCARDED => Services.LocalizationService.Get(STAGE_DISCARDED_KEY),
        _ => Stage.ToString()
    };
}