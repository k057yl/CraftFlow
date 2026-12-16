using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.SharedKernel.Enums.MeatProcessing;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Domain;

public sealed class MeatBatch : AggregateRoot, ITenantEntity
{
    private readonly List<MeatReading> _readings = [];
    private readonly List<MeatConsumedIngredient> _consumedIngredients = [];

    private const int DEFAULT_DURATION_MINUTES = 4320; // 3 суток посола по умолчанию
    private const decimal GRAMS_PER_KG = 1000m;
    private const decimal PERCENT_DIVISOR = 100m;

    public Guid TenantId { get; private set; }
    public Guid RecipeId { get; private set; }
    public Guid TargetProductId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid DestinationWarehouseId { get; private set; }
    public Guid EquipmentLocationId { get; private set; }
    public Guid? ResponsibleUserId { get; private set; }

    public string BatchNumber { get; private set; } = null!;
    public string RecipeName { get; private set; } = null!;

    public decimal RawMeatWeightKg { get; private set; }
    public decimal SaltPercentage { get; private set; }
    public decimal NitriteSaltPercentage { get; private set; }
    public decimal CalculatedTotalSaltGrams => Math.Round(RawMeatWeightKg * GRAMS_PER_KG * (SaltPercentage / PERCENT_DIVISOR), 1);

    public decimal? CurrentWeightKg { get; private set; }
    public decimal TargetTemperature { get; private set; }
    public decimal? TargetHumidityPercentage { get; private set; }
    public string ChamberOrHookInfo { get; private set; } = string.Empty;

    public decimal? ShrinkagePercentage => RawMeatWeightKg > 0 && CurrentWeightKg.HasValue && CurrentWeightKg.Value > 0
        ? Math.Max(0m, Math.Round(((RawMeatWeightKg - CurrentWeightKg.Value) / RawMeatWeightKg) * PERCENT_DIVISOR, 2))
        : null;

    public decimal ActualOutputQuantity { get; private set; }
    public int UnitsCount { get; private set; }
    public decimal? OverheadPercentage { get; private set; }
    public string? DiscardReason { get; private set; }

    public MeatBatchStage Stage { get; private set; }
    public BatchNotificationStage NotificationStage { get; private set; }
    public int TargetDurationMinutes { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? StageChangedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public DateTime? DiscardedAt { get; private set; }

    public IReadOnlyCollection<MeatReading> Readings => _readings.AsReadOnly();
    public IReadOnlyCollection<MeatConsumedIngredient> ConsumedIngredients => _consumedIngredients.AsReadOnly();

    private MeatBatch() { }

    public static MeatBatch Create(
        Guid tenantId,
        Guid recipeId,
        Guid targetProductId,
        Guid warehouseId,
        Guid destinationWarehouseId,
        Guid equipmentLocationId,
        string batchNumber,
        string recipeName,
        decimal rawMeatWeightKg,
        decimal saltPercentage,
        decimal nitriteSaltPercentage,
        decimal targetTemperature,
        decimal? targetHumidityPercentage,
        string chamberOrHookInfo,
        int targetDurationMinutes,
        Guid? responsibleUserId = null)
    {
        if (rawMeatWeightKg <= 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        return new MeatBatch
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            RecipeId = recipeId,
            TargetProductId = targetProductId,
            WarehouseId = warehouseId,
            DestinationWarehouseId = destinationWarehouseId != Guid.Empty ? destinationWarehouseId : warehouseId,
            EquipmentLocationId = equipmentLocationId,
            ResponsibleUserId = responsibleUserId,
            BatchNumber = batchNumber,
            RecipeName = recipeName,
            RawMeatWeightKg = rawMeatWeightKg,
            CurrentWeightKg = rawMeatWeightKg,
            SaltPercentage = saltPercentage,
            NitriteSaltPercentage = nitriteSaltPercentage,
            TargetTemperature = targetTemperature,
            TargetHumidityPercentage = targetHumidityPercentage,
            ChamberOrHookInfo = chamberOrHookInfo,
            TargetDurationMinutes = targetDurationMinutes > 0 ? targetDurationMinutes : DEFAULT_DURATION_MINUTES,
            Stage = MeatBatchStage.CURING_SALTING,
            NotificationStage = BatchNotificationStage.NONE,
            StartedAt = DateTime.UtcNow
        };
    }

    public void AddConsumedIngredient(Guid stockLotId, Guid rawMaterialId, decimal quantity)
    {
        _consumedIngredients.Add(MeatConsumedIngredient.Create(Id, stockLotId, rawMaterialId, quantity, TenantId));
    }

    public MeatReading AddReading(
        decimal? currentWeightKg,
        decimal? temperature,
        decimal? humidityPercentage,
        bool turnedOrSmoked,
        string? sensoryNotes)
    {
        if (Stage is MeatBatchStage.COMPLETED or MeatBatchStage.DISCARDED)
            throw new InvalidOperationException(ErrorCodes.MeatProcessing.BATCH_ALREADY_COMPLETED);

        if (currentWeightKg.HasValue && currentWeightKg.Value > 0)
            CurrentWeightKg = currentWeightKg.Value;

        var reading = MeatReading.Create(Id, currentWeightKg, temperature, humidityPercentage, turnedOrSmoked, sensoryNotes);
        _readings.Add(reading);
        return reading;
    }

    public void AdvanceStage(MeatBatchStage nextStage)
    {
        if (Stage is MeatBatchStage.COMPLETED or MeatBatchStage.DISCARDED)
            throw new InvalidOperationException(ErrorCodes.MeatProcessing.BATCH_ALREADY_COMPLETED);

        if (nextStage is not (MeatBatchStage.DRYING_SMOKING or MeatBatchStage.AGING_MATURATION))
            throw new InvalidOperationException(ErrorCodes.MeatProcessing.INVALID_STAGE_TRANSITION);

        Stage = nextStage;
        StageChangedAt = DateTime.UtcNow;
    }

    public void Complete(decimal actualOutputQuantity, int unitsCount, decimal? overheadPercentage, string? batchNumber)
    {
        if (Stage == MeatBatchStage.DISCARDED)
            throw new InvalidOperationException(ErrorCodes.MeatProcessing.CANNOT_COMPLETE_DISCARDED);

        if (Stage == MeatBatchStage.COMPLETED)
            throw new InvalidOperationException(ErrorCodes.MeatProcessing.BATCH_ALREADY_COMPLETED);

        if (!string.IsNullOrWhiteSpace(batchNumber))
            BatchNumber = batchNumber;

        ActualOutputQuantity = actualOutputQuantity;
        CurrentWeightKg = actualOutputQuantity;
        UnitsCount = unitsCount > 0 ? unitsCount : 1;
        OverheadPercentage = overheadPercentage;
        Stage = MeatBatchStage.COMPLETED;
        CompletedAt = DateTime.UtcNow;
    }

    public void Discard(string reason)
    {
        if (Stage is MeatBatchStage.COMPLETED or MeatBatchStage.DISCARDED)
            throw new InvalidOperationException(ErrorCodes.MeatProcessing.BATCH_ALREADY_COMPLETED);

        DiscardReason = reason;
        Stage = MeatBatchStage.DISCARDED;
        DiscardedAt = DateTime.UtcNow;
    }

    public void AdvanceNotificationStage(BatchNotificationStage nextStage)
    {
        if (nextStage > NotificationStage)
        {
            NotificationStage = nextStage;
        }
    }

    public void ExtendDuration(int additionalMinutes, int preFinalThresholdMinutes, int pre24HThresholdMinutes)
    {
        if (additionalMinutes <= 0)
            return;

        TargetDurationMinutes += additionalMinutes;

        var remainingMinutes = (StartedAt.AddMinutes(TargetDurationMinutes) - DateTime.UtcNow).TotalMinutes;

        if (TargetDurationMinutes > pre24HThresholdMinutes && remainingMinutes > pre24HThresholdMinutes)
        {
            NotificationStage = BatchNotificationStage.STARTED_SENT;
        }
        else if (remainingMinutes > preFinalThresholdMinutes)
        {
            NotificationStage = TargetDurationMinutes > pre24HThresholdMinutes
                ? BatchNotificationStage.PRE_24H_SENT
                : BatchNotificationStage.STARTED_SENT;
        }
        else if (remainingMinutes > 0)
        {
            NotificationStage = BatchNotificationStage.PRE_FINAL_SENT;
        }
    }
}