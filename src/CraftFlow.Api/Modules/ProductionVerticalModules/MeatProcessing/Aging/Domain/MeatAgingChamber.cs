using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Domain;

public sealed class MeatAgingChamber : AggregateRoot, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = null!;
    public decimal TargetTemperature { get; private set; }
    public decimal TargetHumidity { get; private set; }

    private MeatAgingChamber() { }

    public static MeatAgingChamber Create(
        Guid tenantId,
        string name,
        decimal targetTemperature,
        decimal targetHumidity)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException(ErrorCodes.Auth.INVALID_CREDENTIALS);

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(ErrorCodes.CheeseMaking.AGING_CHAMBER_NAME_REQUIRED);

        return new MeatAgingChamber
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            TargetTemperature = targetTemperature,
            TargetHumidity = targetHumidity
        };
    }
}