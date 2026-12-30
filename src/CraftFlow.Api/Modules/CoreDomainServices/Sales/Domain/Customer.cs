using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums.Common;
using CraftFlow.SharedKernel.Enums.Sales;
using CraftFlow.SharedKernel.Result;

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
    private const int MAX_BLOCK_REASON_LENGTH = 500;
    private const string REASON_SEPARATOR = ": ";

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
    public decimal DebtAmount { get; private set; }
    public decimal CreditLimit { get; private set; }
    public int OpenInvoicesCount { get; private set; }
    public int MaxOpenInvoices { get; private set; }
    public BlockMode BlockMode { get; private set; }
    public string? BlockReason { get; private set; }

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
        PaymentTerms paymentTerms = PaymentTerms.ON_DELIVERY,
        decimal creditLimit = 0m,
        int maxOpenInvoices = 0,
        BlockMode blockMode = BlockMode.NONE,
        string? blockReason = null)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(ErrorCodes.Sales.CUSTOMER_NAME_REQUIRED);

        ValidateDiscount(personalDiscountPercentage);
        ValidateLimits(creditLimit, maxOpenInvoices);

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
            PaymentTerms = paymentTerms,
            DebtAmount = 0m,
            CreditLimit = creditLimit,
            OpenInvoicesCount = 0,
            MaxOpenInvoices = maxOpenInvoices,
            BlockMode = blockMode,
            BlockReason = blockMode == BlockMode.NONE ? null : SanitizeBlockReason(blockReason)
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
        PaymentTerms? paymentTerms = null,
        decimal? creditLimit = null,
        int? maxOpenInvoices = null,
        BlockMode? blockMode = null,
        string? blockReason = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(ErrorCodes.Sales.CUSTOMER_NAME_REQUIRED);

        ValidateDiscount(personalDiscountPercentage);

        var targetCreditLimit = creditLimit ?? CreditLimit;
        var targetMaxInvoices = maxOpenInvoices ?? MaxOpenInvoices;
        ValidateLimits(targetCreditLimit, targetMaxInvoices);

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

        CreditLimit = targetCreditLimit;
        MaxOpenInvoices = targetMaxInvoices;

        if (blockMode.HasValue)
        {
            BlockMode = blockMode.Value;
            BlockReason = blockMode.Value == BlockMode.NONE ? null : SanitizeBlockReason(blockReason);
        }
        else if (BlockMode != BlockMode.NONE && blockReason is not null)
        {
            BlockReason = SanitizeBlockReason(blockReason);
        }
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

    public Result ValidateShipmentAllowed(decimal orderTotalAmount)
    {
        if (BlockMode is BlockMode.SHIPMENTS_ONLY or BlockMode.FULL_BLOCK)
        {
            var reason = string.IsNullOrWhiteSpace(BlockReason)
                ? ErrorCodes.Sales.CUSTOMER_BLOCKED
                : $"{ErrorCodes.Sales.CUSTOMER_BLOCKED}{REASON_SEPARATOR}{BlockReason}";
            return Result.Failure(Error.Validation(reason));
        }

        if (PaymentTerms == PaymentTerms.PREPAID && DebtAmount + orderTotalAmount > 0m)
        {
            return Result.Failure(Error.Validation(ErrorCodes.Sales.CUSTOMER_PREPAYMENT_REQUIRED));
        }

        if (PaymentTerms == PaymentTerms.POSTPAID)
        {
            if (CreditLimit > 0m && DebtAmount + orderTotalAmount > CreditLimit)
            {
                return Result.Failure(Error.Validation(ErrorCodes.Sales.CUSTOMER_CREDIT_LIMIT_EXCEEDED));
            }

            if (MaxOpenInvoices > 0 && OpenInvoicesCount + 1 > MaxOpenInvoices)
            {
                return Result.Failure(Error.Validation(ErrorCodes.Sales.CUSTOMER_MAX_OPEN_INVOICES_EXCEEDED));
            }
        }

        return Result.Success();
    }

    public void RegisterOrderPurchase(decimal orderTotalAmount)
    {
        if (orderTotalAmount <= 0m) return;

        TotalSpentAmount += orderTotalAmount;

        if (Tier == CustomerTier.STANDARD && TotalSpentAmount >= VIP_SPENT_THRESHOLD)
        {
            Tier = CustomerTier.VIP;
        }

        if (PaymentTerms == PaymentTerms.POSTPAID)
        {
            DebtAmount += orderTotalAmount;
            OpenInvoicesCount++;
        }
        else if (PaymentTerms == PaymentTerms.PREPAID)
        {
            DebtAmount += orderTotalAmount;
        }
    }

    public Result RegisterPayment(decimal amount, int closedInvoicesCount = 1)
    {
        if (BlockMode == BlockMode.FULL_BLOCK)
        {
            var reason = string.IsNullOrWhiteSpace(BlockReason)
                ? ErrorCodes.Sales.CUSTOMER_BLOCKED
                : $"{ErrorCodes.Sales.CUSTOMER_BLOCKED}{REASON_SEPARATOR}{BlockReason}";
            return Result.Failure(Error.Validation(reason));
        }

        if (amount <= 0m)
            return Result.Failure(Error.Validation(ErrorCodes.General.INVALID_AMOUNT));

        DebtAmount -= amount;

        if (DebtAmount <= 0m)
        {
            OpenInvoicesCount = 0;
        }
        else if (closedInvoicesCount > 0)
        {
            OpenInvoicesCount = Math.Max(0, OpenInvoicesCount - closedInvoicesCount);
        }

        return Result.Success();
    }

    private static void ValidateDiscount(decimal discount)
    {
        if (discount < 0m || discount > MAX_DISCOUNT_PCT)
            throw new ArgumentOutOfRangeException(nameof(discount), ErrorCodes.General.VALIDATION_ERROR);
    }

    private static void ValidateLimits(decimal creditLimit, int maxOpenInvoices)
    {
        if (creditLimit < 0m || maxOpenInvoices < 0)
            throw new ArgumentOutOfRangeException(nameof(creditLimit), ErrorCodes.General.VALIDATION_ERROR);
    }

    private static string? SanitizeBlockReason(string? reason)
    {
        var trimmed = NormalizeOptional(reason);
        if (trimmed is null) return null;
        return trimmed.Length > MAX_BLOCK_REASON_LENGTH ? trimmed[..MAX_BLOCK_REASON_LENGTH] : trimmed;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}