using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Domain;

public sealed class CheeseReading : Entity
{
    public Guid CheeseBatchId { get; private set; }
    public DateTime RecordedAt { get; private set; }
    public decimal? Temperature { get; private set; }
    public decimal? Ph { get; private set; }
    public decimal? AcidityTurner { get; private set; }
    public bool RennetAddedOrCurdCut { get; private set; }
    public string? SensoryNotes { get; private set; }

    private CheeseReading() { }

    public static CheeseReading Create(
        Guid cheeseBatchId,
        decimal? temperature,
        decimal? ph,
        decimal? acidityTurner,
        bool rennetAddedOrCurdCut,
        string? sensoryNotes)
    {
        return new CheeseReading
        {
            Id = Guid.NewGuid(),
            CheeseBatchId = cheeseBatchId,
            RecordedAt = DateTime.UtcNow,
            Temperature = temperature,
            Ph = ph,
            AcidityTurner = acidityTurner,
            RennetAddedOrCurdCut = rennetAddedOrCurdCut,
            SensoryNotes = sensoryNotes
        };
    }
}