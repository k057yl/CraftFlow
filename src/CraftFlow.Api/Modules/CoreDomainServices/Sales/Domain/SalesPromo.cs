using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;

public sealed class SalesPromo : AggregateRoot, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = null!;
    public decimal DiscountPercentage { get; private set; }
    public Guid? ProductId { get; private set; }
    public DateTime StartsAtUtc { get; private set; }
    public DateTime EndsAtUtc { get; private set; }

    private SalesPromo() { }

    public static SalesPromo Create(
        Guid tenantId,
        string name,
        decimal discountPercentage,
        DateTime startsAtUtc,
        DateTime endsAtUtc,
        Guid? productId = null)
    {
        if (tenantId == Guid.Empty || string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        if (discountPercentage <= 0m || discountPercentage > 100m)
            throw new ArgumentOutOfRangeException(nameof(discountPercentage), ErrorCodes.General.VALIDATION_ERROR);

        if (endsAtUtc <= startsAtUtc)
            throw new ArgumentException(ErrorCodes.General.VALIDATION_ERROR);

        return new SalesPromo
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            DiscountPercentage = discountPercentage,
            ProductId = productId,
            StartsAtUtc = startsAtUtc.ToUniversalTime(),
            EndsAtUtc = endsAtUtc.ToUniversalTime(),
            IsActive = true
        };
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}