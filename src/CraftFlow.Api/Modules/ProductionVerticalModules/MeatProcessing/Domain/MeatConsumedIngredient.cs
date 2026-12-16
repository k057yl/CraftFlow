using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Domain;

public sealed class MeatConsumedIngredient : Entity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid MeatBatchId { get; private set; }
    public Guid StockLotId { get; private set; }
    public Guid RawMaterialId { get; private set; }
    public decimal Quantity { get; private set; }

    private MeatConsumedIngredient() { }

    public static MeatConsumedIngredient Create(
        Guid meatBatchId,
        Guid stockLotId,
        Guid rawMaterialId,
        decimal quantity,
        Guid tenantId)
    {
        if (quantity <= 0)
            throw new ArgumentException(ErrorCodes.Production.CONSUMED_INGREDIENT_NEGATIVE_QUANTITY);

        return new MeatConsumedIngredient
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            MeatBatchId = meatBatchId,
            StockLotId = stockLotId,
            RawMaterialId = rawMaterialId,
            Quantity = quantity
        };
    }
}