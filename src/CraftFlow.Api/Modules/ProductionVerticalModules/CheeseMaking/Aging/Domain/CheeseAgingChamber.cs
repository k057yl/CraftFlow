using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Domain;

public sealed class CheeseAgingChamber : AggregateRoot, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = null!;
    public decimal TargetTemperature { get; private set; }
    public decimal TargetHumidity { get; private set; }

    private CheeseAgingChamber() { }

    public static CheeseAgingChamber Create(Guid tenantId, string name, decimal targetTemperature, decimal targetHumidity)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException(ErrorCodes.Auth.INVALID_CREDENTIALS);

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(ErrorCodes.CheeseMaking.AGING_CHAMBER_NAME_REQUIRED);

        return new CheeseAgingChamber
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name,
            TargetTemperature = targetTemperature,
            TargetHumidity = targetHumidity
        };
    }
}