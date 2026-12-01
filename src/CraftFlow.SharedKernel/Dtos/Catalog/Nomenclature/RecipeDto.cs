using CraftFlow.SharedKernel.Enums;

namespace CraftFlow.SharedKernel.Dtos.Catalog.Nomenclature;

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