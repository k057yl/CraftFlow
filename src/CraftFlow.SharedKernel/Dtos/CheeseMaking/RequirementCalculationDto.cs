namespace CraftFlow.SharedKernel.Dtos.CheeseMaking;

public record RequirementCalculationDto(
    string MaterialName,
    decimal RequiredQty,
    decimal AvailableQty,
    bool IsSufficient
);