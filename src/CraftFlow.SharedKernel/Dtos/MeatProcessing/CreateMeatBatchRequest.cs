namespace CraftFlow.SharedKernel.Dtos.MeatProcessing;

public sealed record CreateMeatBatchRequest(
    Guid RecipeId,
    Guid WarehouseId,
    Guid DestinationWarehouseId,
    Guid EquipmentLocationId,
    string BatchNumber,
    decimal RawMeatWeightKg,
    string ChamberOrHookInfo,
    Guid? ResponsibleUserId);