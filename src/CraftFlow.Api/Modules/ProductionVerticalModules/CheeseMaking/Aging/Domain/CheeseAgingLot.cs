using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums.Inventory;
using Stateless;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Domain;

public sealed class CheeseAgingLot : AggregateRoot, ITenantEntity
{
    private StateMachine<AgingState, AgingTrigger>? _stateMachine;
    private readonly List<CheeseAgingLotItem> _items = [];
    private readonly List<CheeseAgingReading> _readings = [];

    public Guid TenantId { get; private set; }
    public Guid ProductionBatchId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid AgingChamberId { get; private set; }
    public Guid? StorageLocationId { get; private set; }
    public string BatchNumber { get; private set; } = null!;

    public IReadOnlyCollection<CheeseAgingLotItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<CheeseAgingReading> Readings => _readings.AsReadOnly();

    public int UnitsCount => _items.Count(i => i.State == AgingItemState.IN_CHAMBER);
    public decimal InitialQuantity { get; private set; }
    public decimal CurrentQuantity => _items.Where(i => i.State == AgingItemState.IN_CHAMBER).Sum(i => i.CurrentWeight);

    public AgingState State { get; private set; }

    public DateTime PlacedAt { get; private set; }
    public DateTime TargetReleaseDate { get; private set; }
    public DateTime? ActualReleaseDate { get; private set; }

    private CheeseAgingLot() { }

    public static CheeseAgingLot Create(
        Guid productionBatchId,
        Guid productId,
        Guid agingChamberId,
        string batchNumber,
        decimal initialQuantity,
        int unitsCount,
        int minAgingDays,
        Guid? storageLocationId = null,
        IReadOnlyList<decimal>? headWeights = null)
    {
        if (initialQuantity <= 0 || unitsCount <= 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        var now = DateTime.UtcNow;

        var lot = new CheeseAgingLot
        {
            Id = Guid.NewGuid(),
            ProductionBatchId = productionBatchId,
            ProductId = productId,
            AgingChamberId = agingChamberId,
            StorageLocationId = storageLocationId,
            BatchNumber = batchNumber,
            InitialQuantity = initialQuantity,
            State = AgingState.IN_CHAMBER,
            PlacedAt = now,
            TargetReleaseDate = now.AddDays(minAgingDays)
        };

        if (headWeights != null && headWeights.Count > 0)
        {
            lot.PopulateItemsWithWeights(headWeights);
        }
        else
        {
            lot.PopulateItems(unitsCount, initialQuantity);
        }

        lot.InitStateMachine();
        return lot;
    }

    public void PopulateItems(int unitsCount, decimal totalWeight)
    {
        _items.Clear();

        if (unitsCount <= 0) return;

        decimal avgWeight = Math.Round(totalWeight / unitsCount, 3);

        for (int i = 1; i <= unitsCount; i++)
        {
            var itemCode = $"{BatchNumber}-{i:D2}";
            _items.Add(CheeseAgingLotItem.Create(Id, itemCode, avgWeight));
        }
    }

    public void PopulateItemsWithWeights(IReadOnlyList<decimal> weights)
    {
        _items.Clear();

        for (int i = 0; i < weights.Count; i++)
        {
            if (weights[i] > 0)
            {
                var itemCode = $"{BatchNumber}-{(i + 1):D2}";
                _items.Add(CheeseAgingLotItem.Create(Id, itemCode, weights[i]));
            }
        }
    }

    public void DiscardUnits(decimal quantity, int unitsToRemove, string reason)
    {
        EnsureMachine();

        if (_stateMachine!.State != AgingState.IN_CHAMBER && _stateMachine!.State != AgingState.READY_FOR_RELEASE)
            throw new InvalidOperationException(ErrorCodes.CheeseMaking.AGING_INVALID_LOT_STATE);

        var activeItems = _items.Where(i => i.State == AgingItemState.IN_CHAMBER).ToList();

        if (activeItems.Count == 0)
            return;

        if (unitsToRemove > 0)
        {
            var itemsToDiscard = activeItems.Take(unitsToRemove).ToList();
            foreach (var item in itemsToDiscard)
            {
                item.Discard(reason);
            }

            activeItems = _items.Where(i => i.State == AgingItemState.IN_CHAMBER).ToList();
        }

        if (quantity > 0 && unitsToRemove == 0 && activeItems.Count > 0)
        {
            decimal lossPerItem = Math.Round(quantity / activeItems.Count, 3);
            foreach (var item in activeItems)
            {
                item.RegisterWeightLoss(lossPerItem);
            }
        }

        if (_items.Count > 0 && _items.All(i => i.State == AgingItemState.DISCARDED))
        {
            ActualReleaseDate = DateTime.UtcNow;
            _stateMachine!.Fire(AgingTrigger.DISCARD);
        }
    }

    public void DiscardSpecificItems(IEnumerable<Guid> itemIds, string reason)
    {
        EnsureMachine();

        if (_stateMachine!.State != AgingState.IN_CHAMBER && _stateMachine!.State != AgingState.READY_FOR_RELEASE)
            throw new InvalidOperationException(ErrorCodes.CheeseMaking.AGING_INVALID_LOT_STATE);

        var targetIds = itemIds.ToHashSet();
        var itemsToDiscard = _items
            .Where(i => targetIds.Contains(i.Id) && i.State == AgingItemState.IN_CHAMBER)
            .ToList();

        foreach (var item in itemsToDiscard)
        {
            item.Discard(reason);
        }

        if (_items.Count > 0 && _items.All(i => i.State == AgingItemState.DISCARDED))
        {
            ActualReleaseDate = DateTime.UtcNow;
            _stateMachine!.Fire(AgingTrigger.DISCARD);
        }
    }

    public void RegisterLoss(decimal actualQuantity, int actualUnitsCount)
    {
        EnsureMachine();

        if (_stateMachine!.State != AgingState.IN_CHAMBER && _stateMachine!.State != AgingState.READY_FOR_RELEASE)
            throw new InvalidOperationException(ErrorCodes.CheeseMaking.AGING_INVALID_LOT_STATE);

        if (actualQuantity <= 0 || actualUnitsCount <= 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        decimal diffWeight = CurrentQuantity - actualQuantity;
        int diffUnits = UnitsCount - actualUnitsCount;

        DiscardUnits(diffWeight > 0 ? diffWeight : 0, diffUnits > 0 ? diffUnits : 0, ErrorCodes.CheeseMaking.AGING_DISCARD_REASON_INVENTORY_LOSS);
    }

    public void Release()
    {
        EnsureMachine();

        foreach (var item in _items.Where(i => i.State == AgingItemState.IN_CHAMBER))
        {
            item.Release();
        }

        ActualReleaseDate = DateTime.UtcNow;
        _stateMachine!.Fire(AgingTrigger.RELEASE);
    }

    public void Discard()
    {
        EnsureMachine();

        foreach (var item in _items.Where(i => i.State == AgingItemState.IN_CHAMBER))
        {
            item.Discard(ErrorCodes.CheeseMaking.AGING_DISCARD_REASON_MANUAL_DISCARD);
        }

        ActualReleaseDate = DateTime.UtcNow;
        _stateMachine!.Fire(AgingTrigger.DISCARD);
    }

    public void UpdateHeadWeights(IReadOnlyList<decimal> newWeights)
    {
        EnsureMachine();

        var activeItems = _items.Where(i => i.State == AgingItemState.IN_CHAMBER).ToList();
        int count = Math.Min(activeItems.Count, newWeights.Count);

        for (int i = 0; i < count; i++)
        {
            if (newWeights[i] > 0)
            {
                activeItems[i].SetFinalWeight(newWeights[i]);
            }
        }
    }

    public CheeseAgingReading AddReading(
        decimal? temperature,
        decimal? humidityPercentage,
        decimal? sampleWeightKg,
        bool flipped,
        bool washedOrBrushed,
        string? sensoryNotes)
    {
        EnsureMachine();

        if (_stateMachine!.State != AgingState.IN_CHAMBER && _stateMachine!.State != AgingState.READY_FOR_RELEASE)
            throw new InvalidOperationException(ErrorCodes.CheeseMaking.AGING_INVALID_LOT_STATE);

        var reading = CheeseAgingReading.Create(
            Id,
            temperature,
            humidityPercentage,
            sampleWeightKg,
            flipped,
            washedOrBrushed,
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
        _stateMachine = new StateMachine<AgingState, AgingTrigger>(
            () => State,
            s => State = s
        );

        _stateMachine.Configure(AgingState.IN_CHAMBER)
            .Permit(AgingTrigger.MARK_READY_FOR_RELEASE, AgingState.READY_FOR_RELEASE)
            .Permit(AgingTrigger.RELEASE, AgingState.RELEASED)
            .Permit(AgingTrigger.DISCARD, AgingState.DISCARDED);

        _stateMachine.Configure(AgingState.READY_FOR_RELEASE)
            .Permit(AgingTrigger.RELEASE, AgingState.RELEASED)
            .Permit(AgingTrigger.DISCARD, AgingState.DISCARDED);
    }
}