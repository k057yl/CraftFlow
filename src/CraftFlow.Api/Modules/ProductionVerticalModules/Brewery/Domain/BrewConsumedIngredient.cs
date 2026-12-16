using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Domain;

public sealed class BrewConsumedIngredient : Entity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid BrewBatchId { get; private set; }
    public Guid StockLotId { get; private set; }
    public Guid RawMaterialId { get; private set; }
    public decimal Quantity { get; private set; }

    private BrewConsumedIngredient() { }

    public static BrewConsumedIngredient Create(
        Guid brewBatchId,
        Guid stockLotId,
        Guid rawMaterialId,
        decimal quantity,
        Guid tenantId)
    {
        if (quantity <= 0)
            throw new ArgumentException(ErrorCodes.Production.CONSUMED_INGREDIENT_NEGATIVE_QUANTITY);

        return new BrewConsumedIngredient
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BrewBatchId = brewBatchId,
            StockLotId = stockLotId,
            RawMaterialId = rawMaterialId,
            Quantity = quantity
        };
    }
}