using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums.Brewery;
using Stateless;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Domain;

public sealed class BrewAgingLot : AggregateRoot, ITenantEntity
{
    private const int MAX_BATCH_NUMBER_LENGTH = 100;
    private const string ITEM_CODE_FORMAT = "{0}-{1:D2}";
    private const int VOLUME_ROUNDING_DECIMALS = 3;

    private StateMachine<BrewAgingState, BrewAgingTrigger>? _stateMachine;
    private readonly List<BrewAgingLotItem> _items = [];
    private readonly List<BrewAgingReading> _readings = [];

    public Guid TenantId { get; private set; }
    public Guid ProductionBatchId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid AgingChamberId { get; private set; }
    public Guid? StorageLocationId { get; private set; }
    public string BatchNumber { get; private set; } = null!;

    public IReadOnlyCollection<BrewAgingLotItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<BrewAgingReading> Readings => _readings.AsReadOnly();

    public int UnitsCount => _items.Count(i => i.State == BrewAgingItemState.IN_CHAMBER);
    public decimal InitialQuantity { get; private set; }
    public decimal CurrentQuantity => _items.Where(i => i.State == BrewAgingItemState.IN_CHAMBER).Sum(i => i.CurrentVolume);

    public BrewAgingState State { get; private set; }

    public DateTime PlacedAt { get; private set; }
    public DateTime TargetReleaseDate { get; private set; }
    public DateTime? ActualReleaseDate { get; private set; }

    private BrewAgingLot() { }

    public static BrewAgingLot Create(
        Guid tenantId,
        Guid productionBatchId,
        Guid productId,
        Guid agingChamberId,
        string batchNumber,
        decimal initialQuantity,
        int unitsCount,
        int minAgingDays,
        Guid? storageLocationId = null,
        IReadOnlyList<decimal>? unitVolumes = null)
    {
        if (initialQuantity <= 0 || unitsCount <= 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        if (string.IsNullOrWhiteSpace(batchNumber))
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        var trimmedBatchNumber = batchNumber.Trim();
        if (trimmedBatchNumber.Length > MAX_BATCH_NUMBER_LENGTH)
            throw new ArgumentException(ErrorCodes.Brewery.AGING_BATCH_NUMBER_MAX_LENGTH_EXCEEDED);

        var now = DateTime.UtcNow;

        var lot = new BrewAgingLot
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductionBatchId = productionBatchId,
            ProductId = productId,
            AgingChamberId = agingChamberId,
            StorageLocationId = storageLocationId,
            BatchNumber = trimmedBatchNumber,
            InitialQuantity = initialQuantity,
            State = BrewAgingState.IN_CHAMBER,
            PlacedAt = now,
            TargetReleaseDate = now.AddDays(minAgingDays)
        };

        if (unitVolumes != null && unitVolumes.Count > 0)
        {
            lot.PopulateItemsWithVolumes(unitVolumes);
        }
        else
        {
            lot.PopulateItems(unitsCount, initialQuantity);
        }

        lot.InitStateMachine();
        return lot;
    }

    public void PopulateItems(int unitsCount, decimal totalVolume)
    {
        _items.Clear();

        if (unitsCount <= 0)
            return;

        var avgVolume = Math.Round(totalVolume / unitsCount, VOLUME_ROUNDING_DECIMALS);

        for (var i = 1; i <= unitsCount; i++)
        {
            var itemCode = string.Format(ITEM_CODE_FORMAT, BatchNumber, i);
            _items.Add(BrewAgingLotItem.Create(Id, itemCode, avgVolume));
        }
    }

    public void PopulateItemsWithVolumes(IReadOnlyList<decimal> volumes)
    {
        _items.Clear();

        for (var i = 0; i < volumes.Count; i++)
        {
            if (volumes[i] > 0)
            {
                var itemCode = string.Format(ITEM_CODE_FORMAT, BatchNumber, i + 1);
                _items.Add(BrewAgingLotItem.Create(Id, itemCode, volumes[i]));
            }
        }
    }

    public void DiscardUnits(decimal quantity, int unitsToRemove, string reason)
    {
        EnsureMachine();

        if (_stateMachine!.State != BrewAgingState.IN_CHAMBER && _stateMachine!.State != BrewAgingState.READY_FOR_RELEASE)
            throw new InvalidOperationException(ErrorCodes.Brewery.AGING_INVALID_LOT_STATE);

        var activeItems = _items.Where(i => i.State == BrewAgingItemState.IN_CHAMBER).ToList();

        if (activeItems.Count == 0)
            return;

        if (unitsToRemove > 0)
        {
            var itemsToDiscard = activeItems.Take(unitsToRemove).ToList();
            foreach (var item in itemsToDiscard)
            {
                item.Discard(reason);
            }

            activeItems = _items.Where(i => i.State == BrewAgingItemState.IN_CHAMBER).ToList();
        }

        if (quantity > 0 && unitsToRemove == 0 && activeItems.Count > 0)
        {
            var lossPerItem = Math.Round(quantity / activeItems.Count, VOLUME_ROUNDING_DECIMALS);
            foreach (var item in activeItems)
            {
                item.RegisterVolumeLoss(lossPerItem);
            }
        }

        if (_items.Count > 0 && _items.All(i => i.State == BrewAgingItemState.DISCARDED))
        {
            ActualReleaseDate = DateTime.UtcNow;
            _stateMachine!.Fire(BrewAgingTrigger.DISCARD);
        }
    }

    public void DiscardSpecificItems(IEnumerable<Guid> itemIds, string reason)
    {
        EnsureMachine();

        if (_stateMachine!.State != BrewAgingState.IN_CHAMBER && _stateMachine!.State != BrewAgingState.READY_FOR_RELEASE)
            throw new InvalidOperationException(ErrorCodes.Brewery.AGING_INVALID_LOT_STATE);

        var targetIds = itemIds.ToHashSet();
        var itemsToDiscard = _items
            .Where(i => targetIds.Contains(i.Id) && i.State == BrewAgingItemState.IN_CHAMBER)
            .ToList();

        foreach (var item in itemsToDiscard)
        {
            item.Discard(reason);
        }

        if (_items.Count > 0 && _items.All(i => i.State == BrewAgingItemState.DISCARDED))
        {
            ActualReleaseDate = DateTime.UtcNow;
            _stateMachine!.Fire(BrewAgingTrigger.DISCARD);
        }
    }

    public void RegisterLoss(decimal actualQuantity, int actualUnitsCount)
    {
        EnsureMachine();

        if (_stateMachine!.State != BrewAgingState.IN_CHAMBER && _stateMachine!.State != BrewAgingState.READY_FOR_RELEASE)
            throw new InvalidOperationException(ErrorCodes.Brewery.AGING_INVALID_LOT_STATE);

        if (actualQuantity <= 0 || actualUnitsCount <= 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        var diffVolume = CurrentQuantity - actualQuantity;
        var diffUnits = UnitsCount - actualUnitsCount;

        DiscardUnits(
            diffVolume > 0 ? diffVolume : 0,
            diffUnits > 0 ? diffUnits : 0,
            ErrorCodes.Brewery.AGING_DISCARD_REASON_INVENTORY_LOSS);
    }

    public void Release()
    {
        EnsureMachine();

        foreach (var item in _items.Where(i => i.State == BrewAgingItemState.IN_CHAMBER))
        {
            item.Release();
        }

        ActualReleaseDate = DateTime.UtcNow;
        _stateMachine!.Fire(BrewAgingTrigger.RELEASE);
    }

    public void Discard()
    {
        EnsureMachine();

        foreach (var item in _items.Where(i => i.State == BrewAgingItemState.IN_CHAMBER))
        {
            item.Discard(ErrorCodes.Brewery.AGING_DISCARD_REASON_MANUAL_DISCARD);
        }

        ActualReleaseDate = DateTime.UtcNow;
        _stateMachine!.Fire(BrewAgingTrigger.DISCARD);
    }

    public void UpdateUnitVolumes(IReadOnlyList<decimal> newVolumes)
    {
        EnsureMachine();

        var activeItems = _items.Where(i => i.State == BrewAgingItemState.IN_CHAMBER).ToList();
        var count = Math.Min(activeItems.Count, newVolumes.Count);

        for (var i = 0; i < count; i++)
        {
            if (newVolumes[i] > 0)
            {
                activeItems[i].SetFinalVolume(newVolumes[i]);
            }
        }
    }

    public BrewAgingReading AddReading(
        decimal? temperature,
        decimal? gravityPlato,
        decimal? ph,
        decimal? pressureBar,
        string? sensoryNotes)
    {
        EnsureMachine();

        if (_stateMachine!.State != BrewAgingState.IN_CHAMBER && _stateMachine!.State != BrewAgingState.READY_FOR_RELEASE)
            throw new InvalidOperationException(ErrorCodes.Brewery.AGING_INVALID_LOT_STATE);

        var reading = BrewAgingReading.Create(
            Id,
            temperature,
            gravityPlato,
            ph,
            pressureBar,
            sensoryNotes);

        _readings.Add(reading);
        return reading;
    }

    private void EnsureMachine()
    {
        if (_stateMachine is null)
            InitStateMachine();
    }

    private void InitStateMachine()
    {
        _stateMachine = new StateMachine<BrewAgingState, BrewAgingTrigger>(
            () => State,
            s => State = s);

        _stateMachine.Configure(BrewAgingState.IN_CHAMBER)
            .Permit(BrewAgingTrigger.MARK_READY_FOR_RELEASE, BrewAgingState.READY_FOR_RELEASE)
            .Permit(BrewAgingTrigger.RELEASE, BrewAgingState.RELEASED)
            .Permit(BrewAgingTrigger.DISCARD, BrewAgingState.DISCARDED);

        _stateMachine.Configure(BrewAgingState.READY_FOR_RELEASE)
            .Permit(BrewAgingTrigger.RELEASE, BrewAgingState.RELEASED)
            .Permit(BrewAgingTrigger.DISCARD, BrewAgingState.DISCARDED);
    }
}