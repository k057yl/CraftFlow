namespace CraftFlow.SharedKernel.Dtos.Catalog;

public record RecipeIngredientDetailDto(
    Guid RawMaterialId,
    string RawMaterialName,
    string UnitOfMeasureCode,
    decimal Quantity
);