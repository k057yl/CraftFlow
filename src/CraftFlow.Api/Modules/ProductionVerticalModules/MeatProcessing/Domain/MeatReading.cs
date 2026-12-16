using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Domain;

public sealed class MeatReading : Entity
{
    public Guid MeatBatchId { get; private set; }
    public DateTime RecordedAt { get; private set; }
    public decimal? CurrentWeightKg { get; private set; }
    public decimal? Temperature { get; private set; }
    public decimal? HumidityPercentage { get; private set; }
    public bool TurnedOrSmoked { get; private set; }
    public string? SensoryNotes { get; private set; }

    private MeatReading() { }

    public static MeatReading Create(
        Guid meatBatchId,
        decimal? currentWeightKg,
        decimal? temperature,
        decimal? humidityPercentage,
        bool turnedOrSmoked,
        string? sensoryNotes)
    {
        return new MeatReading
        {
            Id = Guid.NewGuid(),
            MeatBatchId = meatBatchId,
            RecordedAt = DateTime.UtcNow,
            CurrentWeightKg = currentWeightKg,
            Temperature = temperature,
            HumidityPercentage = humidityPercentage,
            TurnedOrSmoked = turnedOrSmoked,
            SensoryNotes = sensoryNotes
        };
    }
}