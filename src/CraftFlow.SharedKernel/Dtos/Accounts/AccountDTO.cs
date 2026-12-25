using CraftFlow.SharedKernel.Enums.Identity;

namespace CraftFlow.SharedKernel.Dtos.Accounts;
public record CreateTenantUserRequest(
    string Email,
    string Password,
    string FullName,
    TenantRole Role
);

public record LoginResponseDto(
    string Token,
    Guid TenantId,
    string FullName,
    string Email,
    TenantRole Role
);

public record OrganizationAdminDto(
    Guid Id,
    string Name,
    bool IsActive,
    DateTime CreatedAtUtc,
    string SubscriptionStatus,
    DateTime? SubscriptionExpiresAtUtc
)
{
    public string AccessText => IsActive ? "Разрешен" : "Заблокирован";
}

public sealed record TenantUserDto(
    Guid Id,
    string FullName,
    string Email,
    TenantRole Role,
    bool IsActive
);

public record UserLookupDto(Guid Id, string FullName);

public class UserProfileDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    public TenantRole Role { get; set; }
}