using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums.Brewery;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Domain;

public sealed class BrewAgingLotItem : Entity
{
    private const decimal MIN_REMAINING_VOLUME = 0.001m;

    public Guid BrewAgingLotId { get; private set; }
    public string ItemNumber { get; private set; } = null!;
    public decimal InitialVolume { get; private set; }
    public decimal CurrentVolume { get; private set; }
    public BrewAgingItemState State { get; private set; }
    public string? DiscardReason { get; private set; }

    private BrewAgingLotItem() { }

    public static BrewAgingLotItem Create(Guid brewAgingLotId, string itemNumber, decimal volume)
    {
        if (volume <= 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        return new BrewAgingLotItem
        {
            Id = Guid.NewGuid(),
            BrewAgingLotId = brewAgingLotId,
            ItemNumber = itemNumber,
            InitialVolume = volume,
            CurrentVolume = volume,
            State = BrewAgingItemState.IN_CHAMBER
        };
    }

    public void RegisterVolumeLoss(decimal lossQuantity)
    {
        if (State != BrewAgingItemState.IN_CHAMBER)
            throw new InvalidOperationException(ErrorCodes.Brewery.AGING_INVALID_LOT_STATE);

        if (lossQuantity <= 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        CurrentVolume = Math.Max(MIN_REMAINING_VOLUME, CurrentVolume - lossQuantity);
    }

    public void Release()
    {
        if (State != BrewAgingItemState.IN_CHAMBER)
            throw new InvalidOperationException(ErrorCodes.Brewery.AGING_INVALID_LOT_STATE);

        State = BrewAgingItemState.RELEASED;
    }

    public void Discard(string reason)
    {
        if (State == BrewAgingItemState.DISCARDED)
            return;

        State = BrewAgingItemState.DISCARDED;
        DiscardReason = reason;
        CurrentVolume = 0;
    }

    public void SetFinalVolume(decimal volume)
    {
        if (State != BrewAgingItemState.IN_CHAMBER)
            throw new InvalidOperationException(ErrorCodes.Brewery.AGING_INVALID_LOT_STATE);

        if (volume <= 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        CurrentVolume = volume;
    }
}