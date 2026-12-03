using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;

public sealed class Customer : AggregateRoot, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = null!;
    public string? ContactPerson { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? LegalName { get; private set; }
    public string? TaxId { get; private set; }
    public string? DeliveryAddress { get; private set; }
    public string? Notes { get; private set; }

    public decimal PersonalDiscountPercentage { get; private set; }
    public decimal TotalSpentAmount { get; private set; }

    private Customer() { }

    public static Customer Create(
        Guid tenantId,
        string name,
        string? contactPerson = null,
        string? phone = null,
        string? email = null,
        string? legalName = null,
        string? taxId = null,
        string? deliveryAddress = null,
        string? notes = null,
        decimal personalDiscountPercentage = 0m)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(ErrorCodes.Sales.CUSTOMER_NAME_REQUIRED);

        ValidateDiscount(personalDiscountPercentage);

        return new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            ContactPerson = NormalizeOptional(contactPerson),
            Phone = NormalizeOptional(phone),
            Email = NormalizeOptional(email),
            LegalName = NormalizeOptional(legalName),
            TaxId = NormalizeOptional(taxId),
            DeliveryAddress = NormalizeOptional(deliveryAddress),
            Notes = NormalizeOptional(notes),
            PersonalDiscountPercentage = personalDiscountPercentage,
            TotalSpentAmount = 0m
        };
    }

    public void Update(
        string name,
        string? contactPerson = null,
        string? phone = null,
        string? email = null,
        string? legalName = null,
        string? taxId = null,
        string? deliveryAddress = null,
        string? notes = null,
        decimal personalDiscountPercentage = 0m)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(ErrorCodes.Sales.CUSTOMER_NAME_REQUIRED);

        ValidateDiscount(personalDiscountPercentage);

        Name = name.Trim();
        ContactPerson = NormalizeOptional(contactPerson);
        Phone = NormalizeOptional(phone);
        Email = NormalizeOptional(email);
        LegalName = NormalizeOptional(legalName);
        TaxId = NormalizeOptional(taxId);
        DeliveryAddress = NormalizeOptional(deliveryAddress);
        Notes = NormalizeOptional(notes);
        PersonalDiscountPercentage = personalDiscountPercentage;
    }

    public decimal GetEffectiveDiscountPercentage()
    {
        var cumulativeDiscount = TotalSpentAmount switch
        {
            >= 100_000m => 10m,
            >= 50_000m => 5m,
            >= 20_000m => 3m,
            _ => 0m
        };

        return Math.Max(PersonalDiscountPercentage, cumulativeDiscount);
    }

    public void RegisterOrderPurchase(decimal orderTotalAmount)
    {
        if (orderTotalAmount > 0)
        {
            TotalSpentAmount += orderTotalAmount;
        }
    }

    private static void ValidateDiscount(decimal discount)
    {
        if (discount < 0m || discount > 100m)
            throw new ArgumentOutOfRangeException(nameof(discount), ErrorCodes.General.VALIDATION_ERROR);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}