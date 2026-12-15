using CraftFlow.SharedKernel.Enums.Identity;

namespace CraftFlow.SharedKernel.Dtos.Accounts;

public sealed record TenantUserDto(
    Guid Id,
    string FullName,
    string Email,
    TenantRole Role,
    bool IsActive
);