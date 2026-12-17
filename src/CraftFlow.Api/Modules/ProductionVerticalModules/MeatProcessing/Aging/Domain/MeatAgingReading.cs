using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Domain;

public sealed class MeatAgingReading : Entity
{
    public Guid MeatAgingLotId { get; private set; }
    public DateTime RecordedAt { get; private set; }
    public decimal? Temperature { get; private set; }
    public decimal? HumidityPercentage { get; private set; }
    public decimal? SampleWeightKg { get; private set; }
    public bool Turned { get; private set; }
    public bool Smoked { get; private set; }
    public string? SensoryNotes { get; private set; }

    private MeatAgingReading() { }

    public static MeatAgingReading Create(
        Guid meatAgingLotId,
        decimal? temperature,
        decimal? humidityPercentage,
        decimal? sampleWeightKg,
        bool turned,
        bool smoked,
        string? sensoryNotes)
    {
        return new MeatAgingReading
        {
            Id = Guid.NewGuid(),
            MeatAgingLotId = meatAgingLotId,
            RecordedAt = DateTime.UtcNow,
            Temperature = temperature,
            HumidityPercentage = humidityPercentage,
            SampleWeightKg = sampleWeightKg,
            Turned = turned,
            Smoked = smoked,
            SensoryNotes = sensoryNotes
        };
    }
}