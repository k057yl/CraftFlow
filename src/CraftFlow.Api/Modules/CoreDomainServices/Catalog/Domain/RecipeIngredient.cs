using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.CoreDomainServices.Catalog.Domain;

public sealed class RecipeIngredient : Entity
{
    public Guid RecipeId { get; private set; }
    public Recipe Recipe { get; private set; } = null!;

    public Guid? RawMaterialId { get; private set; }
    public RawMaterial? RawMaterial { get; private set; }

    public Guid? ProductId { get; private set; }
    public Product? Product { get; private set; }

    public decimal Quantity { get; private set; }

    public Guid ItemId => RawMaterialId ?? ProductId ?? Guid.Empty;
    public bool IsSemiFinishedProduct => ProductId.HasValue;

    internal RecipeIngredient(Guid recipeId, Guid? rawMaterialId, Guid? productId, decimal quantity)
    {
        if (rawMaterialId.HasValue == productId.HasValue)
            throw new ArgumentException(ErrorCodes.General.VALIDATION_ERROR);

        if (quantity <= 0)
            throw new ArgumentException(ErrorCodes.Catalog.RECIPE_INVALID_INGREDIENT_QUANTITY);

        Id = Guid.NewGuid();
        RecipeId = recipeId;
        RawMaterialId = rawMaterialId;
        ProductId = productId;
        Quantity = quantity;
    }

    internal void UpdateQuantity(decimal newQuantity) => Quantity = newQuantity;

    private RecipeIngredient() { }
}