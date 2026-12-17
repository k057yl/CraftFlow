using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums.MeatProcessing;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Domain;

public sealed class MeatAgingLotItem : Entity
{
    private const decimal MIN_REMAINING_WEIGHT_KG = 0.001m;

    public Guid MeatAgingLotId { get; private set; }
    public string ItemNumber { get; private set; } = null!;
    public decimal InitialWeightKg { get; private set; }
    public decimal CurrentWeightKg { get; private set; }
    public MeatAgingItemState State { get; private set; }
    public string? DiscardReason { get; private set; }

    private MeatAgingLotItem() { }

    public static MeatAgingLotItem Create(Guid meatAgingLotId, string itemNumber, decimal weightKg)
    {
        if (weightKg <= 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        return new MeatAgingLotItem
        {
            Id = Guid.NewGuid(),
            MeatAgingLotId = meatAgingLotId,
            ItemNumber = itemNumber,
            InitialWeightKg = weightKg,
            CurrentWeightKg = weightKg,
            State = MeatAgingItemState.IN_CHAMBER
        };
    }

    public void RegisterWeightLoss(decimal lossKg)
    {
        if (State != MeatAgingItemState.IN_CHAMBER)
            throw new InvalidOperationException(ErrorCodes.CheeseMaking.AGING_INVALID_LOT_STATE);

        if (lossKg <= 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        CurrentWeightKg = Math.Max(MIN_REMAINING_WEIGHT_KG, CurrentWeightKg - lossKg);
    }

    public void SetFinalWeight(decimal weightKg)
    {
        if (State != MeatAgingItemState.IN_CHAMBER)
            throw new InvalidOperationException(ErrorCodes.CheeseMaking.AGING_INVALID_LOT_STATE);

        if (weightKg <= 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        CurrentWeightKg = weightKg;
    }

    public void Release()
    {
        if (State != MeatAgingItemState.IN_CHAMBER)
            throw new InvalidOperationException(ErrorCodes.CheeseMaking.AGING_INVALID_LOT_STATE);

        State = MeatAgingItemState.RELEASED;
    }

    public void Discard(string reason)
    {
        if (State == MeatAgingItemState.DISCARDED)
            return;

        State = MeatAgingItemState.DISCARDED;
        DiscardReason = reason;
        CurrentWeightKg = 0;
    }
}