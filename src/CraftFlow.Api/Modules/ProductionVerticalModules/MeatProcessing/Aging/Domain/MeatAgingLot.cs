using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums.MeatProcessing;
using Stateless;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Domain;

public sealed class MeatAgingLot : AggregateRoot, ITenantEntity
{
    private const decimal PERCENT_DIVISOR = 100m;
    private const int WEIGHT_PRECISION = 3;
    private const int SHRINKAGE_PRECISION = 2;

    private StateMachine<MeatAgingState, MeatAgingTrigger>? _stateMachine;
    private readonly List<MeatAgingLotItem> _items = [];
    private readonly List<MeatAgingReading> _readings = [];

    public Guid TenantId { get; private set; }
    public Guid ProductionBatchId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid MeatAgingChamberId { get; private set; }
    public Guid? StorageLocationId { get; private set; }
    public string BatchNumber { get; private set; } = null!;

    public IReadOnlyCollection<MeatAgingLotItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<MeatAgingReading> Readings => _readings.AsReadOnly();

    public int UnitsCount => _items.Count(i => i.State == MeatAgingItemState.IN_CHAMBER);
    public decimal InitialQuantityKg { get; private set; }
    public decimal CurrentQuantityKg => _items
        .Where(i => i.State == MeatAgingItemState.IN_CHAMBER)
        .Sum(i => i.CurrentWeightKg);

    public decimal ShrinkagePercentage => InitialQuantityKg > 0 && CurrentQuantityKg > 0
        ? Math.Max(0m, Math.Round(((InitialQuantityKg - CurrentQuantityKg) / InitialQuantityKg) * PERCENT_DIVISOR, SHRINKAGE_PRECISION))
        : 0m;

    public MeatAgingState State { get; private set; }
    public DateTime PlacedAt { get; private set; }
    public DateTime TargetReleaseDate { get; private set; }
    public DateTime? ActualReleaseDate { get; private set; }

    private MeatAgingLot() { }

    public static MeatAgingLot Create(
        Guid tenantId,
        Guid productionBatchId,
        Guid productId,
        Guid meatAgingChamberId,
        string batchNumber,
        decimal initialQuantityKg,
        int unitsCount,
        int minAgingDays,
        Guid? storageLocationId = null,
        IReadOnlyList<decimal>? itemWeights = null)
    {
        if (initialQuantityKg <= 0 || unitsCount <= 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        var now = DateTime.UtcNow;

        var lot = new MeatAgingLot
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductionBatchId = productionBatchId,
            ProductId = productId,
            MeatAgingChamberId = meatAgingChamberId,
            StorageLocationId = storageLocationId,
            BatchNumber = batchNumber,
            InitialQuantityKg = initialQuantityKg,
            State = MeatAgingState.IN_CHAMBER,
            PlacedAt = now,
            TargetReleaseDate = now.AddDays(minAgingDays)
        };

        if (itemWeights is { Count: > 0 })
            lot.PopulateItemsWithWeights(itemWeights);
        else
            lot.PopulateItems(unitsCount, initialQuantityKg);

        lot.InitStateMachine();
        return lot;
    }

    public void PopulateItems(int unitsCount, decimal totalWeightKg)
    {
        _items.Clear();
        if (unitsCount <= 0) return;

        var avgWeight = Math.Round(totalWeightKg / unitsCount, WEIGHT_PRECISION);
        for (var i = 1; i <= unitsCount; i++)
        {
            var itemCode = $"{BatchNumber}-{i:D2}";
            _items.Add(MeatAgingLotItem.Create(Id, itemCode, avgWeight));
        }
    }

    public void PopulateItemsWithWeights(IReadOnlyList<decimal> weights)
    {
        _items.Clear();
        for (var i = 0; i < weights.Count; i++)
        {
            if (weights[i] > 0)
            {
                var itemCode = $"{BatchNumber}-{(i + 1):D2}";
                _items.Add(MeatAgingLotItem.Create(Id, itemCode, weights[i]));
            }
        }
    }

    public void UpdateItemWeights(IReadOnlyList<decimal> newWeights)
    {
        EnsureMachine();

        var activeItems = _items.Where(i => i.State == MeatAgingItemState.IN_CHAMBER).ToList();
        var count = Math.Min(activeItems.Count, newWeights.Count);

        for (var i = 0; i < count; i++)
        {
            if (newWeights[i] > 0)
                activeItems[i].SetFinalWeight(newWeights[i]);
        }
    }

    public void DiscardSpecificItems(IEnumerable<Guid> itemIds, string reason)
    {
        EnsureMachine();

        if (_stateMachine!.State is not (MeatAgingState.IN_CHAMBER or MeatAgingState.READY_FOR_RELEASE))
            throw new InvalidOperationException(ErrorCodes.CheeseMaking.AGING_INVALID_LOT_STATE);

        var targetIds = itemIds.ToHashSet();
        var itemsToDiscard = _items
            .Where(i => targetIds.Contains(i.Id) && i.State == MeatAgingItemState.IN_CHAMBER)
            .ToList();

        foreach (var item in itemsToDiscard)
            item.Discard(reason);

        if (_items.Count > 0 && _items.All(i => i.State == MeatAgingItemState.DISCARDED))
        {
            ActualReleaseDate = DateTime.UtcNow;
            _stateMachine!.Fire(MeatAgingTrigger.DISCARD);
        }
    }

    public void Release()
    {
        EnsureMachine();

        foreach (var item in _items.Where(i => i.State == MeatAgingItemState.IN_CHAMBER))
            item.Release();

        ActualReleaseDate = DateTime.UtcNow;
        _stateMachine!.Fire(MeatAgingTrigger.RELEASE);
    }

    public void Discard()
    {
        EnsureMachine();

        foreach (var item in _items.Where(i => i.State == MeatAgingItemState.IN_CHAMBER))
            item.Discard(ErrorCodes.CheeseMaking.AGING_DISCARD_REASON_MANUAL_DISCARD);

        ActualReleaseDate = DateTime.UtcNow;
        _stateMachine!.Fire(MeatAgingTrigger.DISCARD);
    }

    public MeatAgingReading AddReading(
        decimal? temperature,
        decimal? humidityPercentage,
        decimal? sampleWeightKg,
        bool turned,
        bool smoked,
        string? sensoryNotes)
    {
        EnsureMachine();

        if (_stateMachine!.State is not (MeatAgingState.IN_CHAMBER or MeatAgingState.READY_FOR_RELEASE))
            throw new InvalidOperationException(ErrorCodes.CheeseMaking.AGING_INVALID_LOT_STATE);

        var reading = MeatAgingReading.Create(
            Id,
            temperature,
            humidityPercentage,
            sampleWeightKg,
            turned,
            smoked,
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
        _stateMachine = new StateMachine<MeatAgingState, MeatAgingTrigger>(
            () => State,
            s => State = s);

        _stateMachine.Configure(MeatAgingState.IN_CHAMBER)
            .Permit(MeatAgingTrigger.MARK_READY_FOR_RELEASE, MeatAgingState.READY_FOR_RELEASE)
            .Permit(MeatAgingTrigger.RELEASE, MeatAgingState.RELEASED)
            .Permit(MeatAgingTrigger.DISCARD, MeatAgingState.DISCARDED);

        _stateMachine.Configure(MeatAgingState.READY_FOR_RELEASE)
            .Permit(MeatAgingTrigger.RELEASE, MeatAgingState.RELEASED)
            .Permit(MeatAgingTrigger.DISCARD, MeatAgingState.DISCARDED);
    }
}