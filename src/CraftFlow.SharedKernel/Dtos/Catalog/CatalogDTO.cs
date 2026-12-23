using CraftFlow.SharedKernel.Enums;

namespace CraftFlow.SharedKernel.Dtos.Catalog;

public record IngredientItemDto(
    Guid? RawMaterialId,
    Guid? ProductId,
    string Name,
    string UnitOfMeasureCode,
    decimal Quantity,
    bool IsSemiFinished = false
)
{
    private const string DISPLAY_NO_UOM_FMT = "{0} — {1}";
    private const string DISPLAY_WITH_UOM_FMT = "{0} — {1} {2}";

    public Guid ItemId => RawMaterialId ?? ProductId ?? Guid.Empty;

    public string DisplayInfo => string.IsNullOrWhiteSpace(UnitOfMeasureCode)
        ? string.Format(DISPLAY_NO_UOM_FMT, Name, Quantity)
        : string.Format(DISPLAY_WITH_UOM_FMT, Name, Quantity, UnitOfMeasureCode);
}

public record ProductDto(
    Guid Id,
    string Name,
    Guid UnitOfMeasureId,
    string UnitOfMeasureCode,
    bool IsSemiFinished = false
);

public record RawMaterialDto(
    Guid Id,
    string Name,
    Guid UnitOfMeasureId,
    string UnitOfMeasureCode,
    bool IsArchived = false
);

public record RecipeDetailsDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string Name,
    decimal TargetOutputQuantity,
    bool IsAgingRequired,
    int? DefaultMinAgingDays,
    List<RecipeIngredientDetailDto> Ingredients
);

public record RecipeDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string Name,
    AppModule TargetModule,
    decimal TargetOutputQuantity,
    bool IsAgingRequired,
    int? DefaultMinAgingDays,
    List<RecipeIngredientDetailDto> Ingredients,
    bool IsArchived = false,
    int TargetDurationMinutes = 180,
    int ReminderMinutesBeforeEnd = 15,
    int? DefaultShelfLifeDays = null,
    decimal? DefaultOverheadPercentage = null,
    string? TechnologyNotes = null
);

public record RecipeIngredientDetailDto(
    Guid? RawMaterialId,
    Guid? ProductId,
    string Name,
    string UnitOfMeasureCode,
    decimal Quantity,
    bool IsSemiFinished = false
)
{
    public Guid ItemId => RawMaterialId ?? ProductId ?? Guid.Empty;
}

public record RecipeIngredientDto(
    Guid? RawMaterialId,
    decimal Quantity,
    Guid? ProductId = null
);

public record UnitOfMeasureDto(Guid Id, string Name, string Code);