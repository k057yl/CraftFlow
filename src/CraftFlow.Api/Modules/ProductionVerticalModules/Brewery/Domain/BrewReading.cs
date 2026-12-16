using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Domain;

public sealed class BrewReading : Entity
{
    public Guid BrewBatchId { get; private set; }
    public DateTime RecordedAt { get; private set; }
    public decimal? GravityPlato { get; private set; }
    public decimal? Ph { get; private set; }
    public decimal? Temperature { get; private set; }
    public decimal? PressureBar { get; private set; }
    public bool DryHoppedOrTransferred { get; private set; }
    public string? SensoryNotes { get; private set; }

    private BrewReading() { }

    public static BrewReading Create(
        Guid brewBatchId,
        decimal? gravityPlato,
        decimal? ph,
        decimal? temperature,
        decimal? pressureBar,
        bool dryHoppedOrTransferred,
        string? sensoryNotes)
    {
        return new BrewReading
        {
            Id = Guid.NewGuid(),
            BrewBatchId = brewBatchId,
            RecordedAt = DateTime.UtcNow,
            GravityPlato = gravityPlato,
            Ph = ph,
            Temperature = temperature,
            PressureBar = pressureBar,
            DryHoppedOrTransferred = dryHoppedOrTransferred,
            SensoryNotes = sensoryNotes
        };
    }
}