using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums.Brewery;
using CraftFlow.SharedKernel.Enums.Inventory;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Domain;

public sealed class BrewBatch : AggregateRoot, ITenantEntity
{
    private readonly List<BrewReading> _readings = [];
    private readonly List<BrewConsumedIngredient> _consumedIngredients = [];

    private const decimal ABV_PLATO_COEFFICIENT = 0.52m;

    public Guid TenantId { get; private set; }
    public Guid RecipeId { get; private set; }
    public Guid TargetProductId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid DestinationWarehouseId { get; private set; }
    public Guid EquipmentLocationId { get; private set; }
    public Guid? ResponsibleUserId { get; private set; }

    public string BatchNumber { get; private set; } = null!;
    public string RecipeName { get; private set; } = null!;

    public decimal PlannedVolumeLiters { get; private set; }
    public decimal? OriginalGravityPlato { get; private set; }
    public decimal? CurrentGravityPlato { get; private set; }
    public decimal? CurrentPh { get; private set; }
    public string FermenterInfo { get; private set; } = string.Empty;

    public decimal? CalculatedAbv => OriginalGravityPlato.HasValue && CurrentGravityPlato.HasValue
        ? Math.Max(0m, Math.Round((OriginalGravityPlato.Value - CurrentGravityPlato.Value) * ABV_PLATO_COEFFICIENT, 2))
        : null;

    public decimal ActualOutputQuantity { get; private set; }
    public int UnitsCount { get; private set; }
    public decimal? OverheadPercentage { get; private set; }
    public string? DiscardReason { get; private set; }

    public BrewStage Stage { get; private set; }
    public BatchNotificationStage NotificationStage { get; private set; }
    public int TargetDurationMinutes { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? AgingStartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public DateTime? DiscardedAt { get; private set; }

    public IReadOnlyCollection<BrewReading> Readings => _readings.AsReadOnly();
    public IReadOnlyCollection<BrewConsumedIngredient> ConsumedIngredients => _consumedIngredients.AsReadOnly();

    private BrewBatch() { }

    public static BrewBatch Create(
        Guid tenantId,
        Guid recipeId,
        Guid targetProductId,
        Guid warehouseId,
        Guid destinationWarehouseId,
        Guid equipmentLocationId,
        string batchNumber,
        string recipeName,
        decimal plannedVolumeLiters,
        string fermenterInfo,
        int targetDurationMinutes,
        decimal? originalGravityPlato = null,
        decimal? initialPh = null,
        Guid? responsibleUserId = null)
    {
        if (plannedVolumeLiters <= 0 || targetDurationMinutes <= 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        return new BrewBatch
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
            PlannedVolumeLiters = plannedVolumeLiters,
            OriginalGravityPlato = originalGravityPlato,
            CurrentGravityPlato = originalGravityPlato,
            CurrentPh = initialPh,
            FermenterInfo = fermenterInfo,
            TargetDurationMinutes = targetDurationMinutes,
            Stage = BrewStage.BREWING_AND_PRIMARY,
            NotificationStage = BatchNotificationStage.NONE,
            StartedAt = DateTime.UtcNow
        };
    }

    public void AddConsumedIngredient(Guid stockLotId, Guid rawMaterialId, decimal quantity)
    {
        _consumedIngredients.Add(BrewConsumedIngredient.Create(Id, stockLotId, rawMaterialId, quantity, TenantId));
    }

    public BrewReading AddReading(
        decimal? gravityPlato,
        decimal? ph,
        decimal? temperature,
        decimal? pressureBar,
        bool dryHoppedOrTransferred,
        string? sensoryNotes)
    {
        if (Stage is BrewStage.COMPLETED or BrewStage.DISCARDED)
            throw new InvalidOperationException(ErrorCodes.Brewery.BATCH_ALREADY_COMPLETED);

        if (gravityPlato.HasValue)
            CurrentGravityPlato = gravityPlato.Value;

        if (ph.HasValue)
            CurrentPh = ph.Value;

        var reading = BrewReading.Create(Id, gravityPlato, ph, temperature, pressureBar, dryHoppedOrTransferred, sensoryNotes);
        _readings.Add(reading);
        return reading;
    }

    public void MarkAsTransferredToAging()
    {
        if (Stage != BrewStage.BREWING_AND_PRIMARY)
            throw new InvalidOperationException(ErrorCodes.Brewery.INVALID_STAGE_FOR_CONDITIONING);

        Stage = BrewStage.IN_AGING;
        AgingStartedAt = DateTime.UtcNow;
    }

    public void ReleaseFromAging(decimal finalQuantity)
    {
        if (Stage != BrewStage.IN_AGING)
            throw new InvalidOperationException(ErrorCodes.Brewery.AGING_INVALID_LOT_STATE);

        ActualOutputQuantity = finalQuantity;
        Stage = BrewStage.COMPLETED;
        CompletedAt = DateTime.UtcNow;
    }

    public void Complete(decimal actualOutputQuantity, int unitsCount, decimal? overheadPercentage, string? batchNumber)
    {
        if (Stage == BrewStage.DISCARDED)
            throw new InvalidOperationException(ErrorCodes.Brewery.CANNOT_COMPLETE_DISCARDED);

        if (Stage == BrewStage.COMPLETED)
            throw new InvalidOperationException(ErrorCodes.Brewery.BATCH_ALREADY_COMPLETED);

        if (!string.IsNullOrWhiteSpace(batchNumber))
            BatchNumber = batchNumber;

        ActualOutputQuantity = actualOutputQuantity;
        UnitsCount = unitsCount > 0 ? unitsCount : 1;
        OverheadPercentage = overheadPercentage;
        Stage = BrewStage.COMPLETED;
        CompletedAt = DateTime.UtcNow;
    }

    public void Discard(string reason)
    {
        if (Stage is BrewStage.COMPLETED or BrewStage.DISCARDED)
            throw new InvalidOperationException(ErrorCodes.Brewery.BATCH_ALREADY_COMPLETED);

        DiscardReason = reason;
        Stage = BrewStage.DISCARDED;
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