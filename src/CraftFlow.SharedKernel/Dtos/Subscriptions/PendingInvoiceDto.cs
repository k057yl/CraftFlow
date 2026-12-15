namespace CraftFlow.SharedKernel.Dtos.Subscriptions;
public record PendingInvoiceDto(
    Guid Id,
    Guid TenantId,
    string OrganizationName,
    string PlanCode,
    int DaysRequested,
    DateTime CreatedAtUtc
);