using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums.Identity;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Domain;

public sealed class User : AggregateRoot
{
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public string FullName { get; private set; } = null!;

    public string? OtpCodeHash { get; private set; }
    public DateTime? OtpExpiresAtUtc { get; private set; }

    public UserStatus Status { get; private set; }

    public long? TelegramChatId { get; private set; }
    public string? TelegramUsername { get; private set; }
    public DateTime? TelegramLinkedAtUtc { get; private set; }
    public bool IsTelegramNotificationsEnabled { get; private set; } = true;

    public string? TelegramLinkToken { get; private set; }
    public DateTime? TelegramLinkTokenExpiresAtUtc { get; private set; }

    private User() { }

    public static User Create(string email, string passwordHash, string fullName, bool requireOtp = false)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            FullName = fullName.Trim(),
            Status = requireOtp ? UserStatus.PENDING_ACTIVATION : UserStatus.ACTIVE
        };
    }

    public void SetOtpCode(string codeHash, DateTime expiresAtUtc)
    {
        OtpCodeHash = codeHash;
        OtpExpiresAtUtc = expiresAtUtc;
    }

    public void ClearOtpCode()
    {
        OtpCodeHash = null;
        OtpExpiresAtUtc = null;
    }

    public void SetTelegramLinkToken(string token, DateTime expiresAtUtc)
    {
        TelegramLinkToken = token;
        TelegramLinkTokenExpiresAtUtc = expiresAtUtc;
    }

    public void LinkTelegram(long chatId, string? username)
    {
        TelegramChatId = chatId;
        TelegramUsername = string.IsNullOrWhiteSpace(username) ? null : username.Trim().TrimStart('@');
        TelegramLinkedAtUtc = DateTime.UtcNow;
        IsTelegramNotificationsEnabled = true;
        TelegramLinkToken = null;
        TelegramLinkTokenExpiresAtUtc = null;
    }

    public void UpdateTelegramUsername(string? username)
    {
        var normalized = string.IsNullOrWhiteSpace(username) ? null : username.Trim().TrimStart('@');
        if (TelegramUsername != normalized)
        {
            TelegramUsername = normalized;
        }
    }

    public void UnlinkTelegram()
    {
        TelegramChatId = null;
        TelegramUsername = null;
        TelegramLinkedAtUtc = null;
        TelegramLinkToken = null;
        TelegramLinkTokenExpiresAtUtc = null;
    }

    public void SetTelegramNotifications(bool isEnabled)
    {
        IsTelegramNotificationsEnabled = isEnabled;
    }

    public void Activate() => Status = UserStatus.ACTIVE;
    public void Deactivate() => Status = UserStatus.BLOCKED;
    public void Block() => Status = UserStatus.BLOCKED;
}