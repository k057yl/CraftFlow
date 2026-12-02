namespace CraftFlow.SharedKernel.Dtos.Production;

public record RequirementCalculationDto(
    string MaterialName,
    decimal RequiredQty,
    decimal AvailableQty,
    bool IsSufficient
);