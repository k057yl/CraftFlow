namespace CraftFlow.SharedKernel.Dtos.CheeseMaking;

public record BatchReadyForAgingDto(
    Guid Id,
    string Name,
    int DefaultAgingDays,
    int UnitsCount = 1
);