namespace CraftFlow.SharedKernel.Dtos.CheeseMaking;

public record RequirementItemDto(
    string MaterialName,
    decimal RequiredQty,
    decimal AvailableQty,
    bool IsSufficient
);