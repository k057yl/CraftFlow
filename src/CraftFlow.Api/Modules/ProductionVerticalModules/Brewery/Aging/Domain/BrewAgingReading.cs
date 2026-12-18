using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Domain;

public sealed class BrewAgingReading : Entity
{
    public Guid BrewAgingLotId { get; private set; }
    public DateTime RecordedAt { get; private set; }
    public decimal? Temperature { get; private set; }
    public decimal? GravityPlato { get; private set; }
    public decimal? Ph { get; private set; }
    public decimal? PressureBar { get; private set; }
    public string? SensoryNotes { get; private set; }

    private BrewAgingReading() { }

    public static BrewAgingReading Create(
        Guid brewAgingLotId,
        decimal? temperature,
        decimal? gravityPlato,
        decimal? ph,
        decimal? pressureBar,
        string? sensoryNotes)
    {
        return new BrewAgingReading
        {
            Id = Guid.NewGuid(),
            BrewAgingLotId = brewAgingLotId,
            RecordedAt = DateTime.UtcNow,
            Temperature = temperature,
            GravityPlato = gravityPlato,
            Ph = ph,
            PressureBar = pressureBar,
            SensoryNotes = sensoryNotes
        };
    }
}