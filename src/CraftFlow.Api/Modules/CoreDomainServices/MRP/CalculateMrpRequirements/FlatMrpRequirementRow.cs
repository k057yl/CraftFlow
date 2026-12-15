namespace CraftFlow.Api.Modules.CoreDomainServices.MRP.CalculateMrpRequirements;

public sealed class FlatMrpRequirementRow
{
    public Guid BatchId { get; set; }
    public string BatchName { get; set; } = string.Empty;
    public string RecipeName { get; set; } = string.Empty;
    public decimal PlannedOutputQuantity { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public Guid RawMaterialId { get; set; }
    public string RawMaterialName { get; set; } = string.Empty;
    public decimal RequiredQuantity { get; set; }
    public decimal CurrentStockQuantity { get; set; }
    public decimal OnOrderQuantity { get; set; }
}