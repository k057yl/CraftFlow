using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums.Sales;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;

public sealed class Customer : AggregateRoot, ITenantEntity
{
    private const decimal VIP_SPENT_THRESHOLD = 50_000m;
    private const decimal DISCOUNT_TIER_1_THRESHOLD = 20_000m;
    private const decimal DISCOUNT_TIER_2_THRESHOLD = 50_000m;
    private const decimal DISCOUNT_TIER_3_THRESHOLD = 100_000m;
    private const decimal DISCOUNT_TIER_1_PCT = 3m;
    private const decimal DISCOUNT_TIER_2_PCT = 5m;
    private const decimal DISCOUNT_TIER_3_PCT = 10m;
    private const decimal MAX_DISCOUNT_PCT = 100m;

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

    public CustomerTier Tier { get; private set; }
    public SalesChannel Channel { get; private set; }
    public PaymentTerms PaymentTerms { get; private set; }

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
        decimal personalDiscountPercentage = 0m,
        CustomerTier tier = CustomerTier.STANDARD,
        SalesChannel channel = SalesChannel.RETAIL,
        PaymentTerms paymentTerms = PaymentTerms.ON_DELIVERY)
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
            TotalSpentAmount = 0m,
            Tier = tier,
            Channel = channel,
            PaymentTerms = paymentTerms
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
        decimal personalDiscountPercentage = 0m,
        CustomerTier? tier = null,
        SalesChannel? channel = null,
        PaymentTerms? paymentTerms = null)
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

        if (tier.HasValue) Tier = tier.Value;
        if (channel.HasValue) Channel = channel.Value;
        if (paymentTerms.HasValue) PaymentTerms = paymentTerms.Value;
    }

    public decimal GetEffectiveDiscountPercentage()
    {
        var cumulativeDiscount = TotalSpentAmount switch
        {
            >= DISCOUNT_TIER_3_THRESHOLD => DISCOUNT_TIER_3_PCT,
            >= DISCOUNT_TIER_2_THRESHOLD => DISCOUNT_TIER_2_PCT,
            >= DISCOUNT_TIER_1_THRESHOLD => DISCOUNT_TIER_1_PCT,
            _ => 0m
        };

        return Math.Max(PersonalDiscountPercentage, cumulativeDiscount);
    }

    public void RegisterOrderPurchase(decimal orderTotalAmount)
    {
        if (orderTotalAmount <= 0m) return;

        TotalSpentAmount += orderTotalAmount;

        if (Tier == CustomerTier.STANDARD && TotalSpentAmount >= VIP_SPENT_THRESHOLD)
        {
            Tier = CustomerTier.VIP;
        }
    }

    private static void ValidateDiscount(decimal discount)
    {
        if (discount < 0m || discount > MAX_DISCOUNT_PCT)
            throw new ArgumentOutOfRangeException(nameof(discount), ErrorCodes.General.VALIDATION_ERROR);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}