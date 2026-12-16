using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Domain;

public sealed class AgingReading : Entity
{
    public Guid AgingLotId { get; private set; }
    public DateTime RecordedAt { get; private set; }
    public decimal? Temperature { get; private set; }
    public decimal? HumidityPercentage { get; private set; }
    public decimal? SampleWeightKg { get; private set; }
    public bool Flipped { get; private set; }
    public bool WashedOrBrushed { get; private set; }
    public string? SensoryNotes { get; private set; }

    private AgingReading() { }

    public static AgingReading Create(
        Guid agingLotId,
        decimal? temperature,
        decimal? humidityPercentage,
        decimal? sampleWeightKg,
        bool flipped,
        bool washedOrBrushed,
        string? sensoryNotes)
    {
        return new AgingReading
        {
            Id = Guid.NewGuid(),
            AgingLotId = agingLotId,
            RecordedAt = DateTime.UtcNow,
            Temperature = temperature,
            HumidityPercentage = humidityPercentage,
            SampleWeightKg = sampleWeightKg,
            Flipped = flipped,
            WashedOrBrushed = washedOrBrushed,
            SensoryNotes = sensoryNotes
        };
    }
}