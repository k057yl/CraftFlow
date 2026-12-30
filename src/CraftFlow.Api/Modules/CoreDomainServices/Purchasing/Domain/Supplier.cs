using System.Text.RegularExpressions;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums.Common;
using CraftFlow.SharedKernel.Result;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Domain;

public sealed partial class Supplier : AggregateRoot, ITenantEntity
{
    private const int MAX_BLOCK_REASON_LENGTH = 500;
    private const string PLUS_PREFIX = "+";

    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = null!;
    public string? LegalName { get; private set; }
    public string? TaxId { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public string? Notes { get; private set; }

    public PaymentTerms PaymentTerms { get; private set; }
    public decimal DebtAmount { get; private set; }
    public decimal CreditLimit { get; private set; }
    public int OpenInvoicesCount { get; private set; }
    public int MaxOpenInvoices { get; private set; }
    public BlockMode BlockMode { get; private set; }
    public string? BlockReason { get; private set; }

    private Supplier() { }

    public static Supplier Create(
        Guid tenantId,
        string name,
        string? legalName = null,
        string? taxId = null,
        string? phone = null,
        string? email = null,
        string? address = null,
        string? notes = null,
        PaymentTerms paymentTerms = PaymentTerms.ON_DELIVERY,
        decimal creditLimit = 0m,
        int maxOpenInvoices = 0,
        BlockMode blockMode = BlockMode.NONE,
        string? blockReason = null)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        var sanitizedName = SanitizeString(name);
        if (string.IsNullOrWhiteSpace(sanitizedName))
            throw new ArgumentException(ErrorCodes.Procurement.SUPPLIER_NAME_REQUIRED);

        ValidateLimits(creditLimit, maxOpenInvoices);

        return new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = sanitizedName,
            LegalName = SanitizeNullableString(legalName),
            TaxId = SanitizeTaxId(taxId),
            Phone = SanitizePhone(phone),
            Email = SanitizeEmail(email),
            Address = SanitizeNullableString(address),
            Notes = SanitizeNullableString(notes),
            PaymentTerms = paymentTerms,
            DebtAmount = 0m,
            CreditLimit = creditLimit,
            OpenInvoicesCount = 0,
            MaxOpenInvoices = maxOpenInvoices,
            BlockMode = blockMode,
            BlockReason = blockMode == BlockMode.NONE ? null : SanitizeBlockReason(blockReason)
        };
    }

    public void UpdateInfo(
        string name,
        string? legalName,
        string? taxId,
        string? phone,
        string? email,
        string? address,
        string? notes,
        PaymentTerms? paymentTerms = null,
        decimal? creditLimit = null,
        int? maxOpenInvoices = null,
        BlockMode? blockMode = null,
        string? blockReason = null)
    {
        var sanitizedName = SanitizeString(name);
        if (string.IsNullOrWhiteSpace(sanitizedName))
            throw new ArgumentException(ErrorCodes.Procurement.SUPPLIER_NAME_REQUIRED);

        var targetCreditLimit = creditLimit ?? CreditLimit;
        var targetMaxInvoices = maxOpenInvoices ?? MaxOpenInvoices;
        ValidateLimits(targetCreditLimit, targetMaxInvoices);

        Name = sanitizedName;
        LegalName = SanitizeNullableString(legalName);
        TaxId = SanitizeTaxId(taxId);
        Phone = SanitizePhone(phone);
        Email = SanitizeEmail(email);
        Address = SanitizeNullableString(address);
        Notes = SanitizeNullableString(notes);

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

    public void UpdateDetails(
        string name,
        string? legalName,
        string? taxId,
        string? phone,
        string? email,
        string? address,
        string? notes) => UpdateInfo(name, legalName, taxId, phone, email, address, notes);

    public Result ValidateProcurementAllowed(decimal orderTotalAmount)
    {
        if (BlockMode is BlockMode.SHIPMENTS_ONLY or BlockMode.FULL_BLOCK)
        {
            var reason = string.IsNullOrWhiteSpace(BlockReason)
                ? ErrorCodes.Procurement.SUPPLIER_BLOCKED
                : $"{ErrorCodes.Procurement.SUPPLIER_BLOCKED}: {BlockReason}";
            return Result.Failure(Error.Validation(reason));
        }

        if (PaymentTerms == PaymentTerms.PREPAID && DebtAmount + orderTotalAmount > 0m)
        {
            return Result.Failure(Error.Validation(ErrorCodes.Procurement.SUPPLIER_PREPAYMENT_REQUIRED));
        }

        if (PaymentTerms == PaymentTerms.POSTPAID)
        {
            if (CreditLimit > 0m && DebtAmount + orderTotalAmount > CreditLimit)
            {
                return Result.Failure(Error.Validation(ErrorCodes.Procurement.SUPPLIER_CREDIT_LIMIT_EXCEEDED));
            }

            if (MaxOpenInvoices > 0 && OpenInvoicesCount + 1 > MaxOpenInvoices)
            {
                return Result.Failure(Error.Validation(ErrorCodes.Procurement.SUPPLIER_MAX_OPEN_INVOICES_EXCEEDED));
            }
        }

        return Result.Success();
    }

    public void RegisterReceipt(decimal orderTotalAmount)
    {
        if (orderTotalAmount <= 0m) return;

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
                ? ErrorCodes.Procurement.SUPPLIER_BLOCKED
                : $"{ErrorCodes.Procurement.SUPPLIER_BLOCKED}: {BlockReason}";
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

    public void Deactivate() => Archive();
    public void Activate() => Restore();

    private static void ValidateLimits(decimal creditLimit, int maxOpenInvoices)
    {
        if (creditLimit < 0m || maxOpenInvoices < 0)
            throw new ArgumentOutOfRangeException(nameof(creditLimit), ErrorCodes.General.VALIDATION_ERROR);
    }

    private static string SanitizeString(string input) => input.Trim();
    private static string? SanitizeNullableString(string? input) => string.IsNullOrWhiteSpace(input) ? null : input.Trim();

    private static string? SanitizeBlockReason(string? reason)
    {
        var trimmed = SanitizeNullableString(reason);
        if (trimmed is null) return null;
        return trimmed.Length > MAX_BLOCK_REASON_LENGTH ? trimmed[..MAX_BLOCK_REASON_LENGTH] : trimmed;
    }

    private static string? SanitizeTaxId(string? taxId)
    {
        if (string.IsNullOrWhiteSpace(taxId)) return null;
        return DigitsOnlyRegex().Replace(taxId.Trim(), string.Empty);
    }

    private static string? SanitizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;
        return email.Trim().ToLowerInvariant();
    }

    private static string? SanitizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return null;

        var trimmed = phone.Trim();
        bool hasPlus = trimmed.StartsWith(PLUS_PREFIX, StringComparison.Ordinal);
        var digitsOnly = DigitsOnlyRegex().Replace(trimmed, string.Empty);

        if (string.IsNullOrEmpty(digitsOnly)) return null;

        return hasPlus ? $"{PLUS_PREFIX}{digitsOnly}" : digitsOnly;
    }

    [GeneratedRegex(@"[^\d]")]
    private static partial Regex DigitsOnlyRegex();
}