using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Domain;

public sealed class BrewAgingChamber : AggregateRoot, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = null!;
    public decimal TargetTemperature { get; private set; }
    public decimal? MaxCapacityLiters { get; private set; }

    private BrewAgingChamber() { }

    public static BrewAgingChamber Create(
        Guid tenantId,
        string name,
        decimal targetTemperature,
        decimal? maxCapacityLiters = null)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException(ErrorCodes.Auth.INVALID_CREDENTIALS);

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(ErrorCodes.Brewery.AGING_CHAMBER_NAME_REQUIRED);

        if (maxCapacityLiters is <= 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        return new BrewAgingChamber
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            TargetTemperature = targetTemperature,
            MaxCapacityLiters = maxCapacityLiters
        };
    }
}