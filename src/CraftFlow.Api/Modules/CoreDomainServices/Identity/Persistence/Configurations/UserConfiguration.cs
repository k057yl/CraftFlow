using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.CoreDomainServices.Identity.Domain;
using CraftFlow.SharedKernel.Enums.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable(DbTables.USERS, DbSchemas.IDENTITY);

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(u => u.PasswordHash)
            .IsRequired();

        builder.Property(u => u.FullName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(u => u.Status)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(UserStatus.ACTIVE);

        builder.Property(u => u.OtpCodeHash)
            .HasMaxLength(100);

        builder.Property(u => u.OtpExpiresAtUtc);

        builder.Property(u => u.TelegramChatId);

        builder.Property(u => u.TelegramUsername)
            .HasMaxLength(64);

        builder.Property(u => u.TelegramLanguageCode)
            .HasMaxLength(16);

        builder.Property(u => u.TelegramLinkedAtUtc);

        builder.Property(u => u.IsTelegramNotificationsEnabled)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(u => u.TelegramLinkToken)
            .HasMaxLength(64);

        builder.Property(u => u.TelegramLinkTokenExpiresAtUtc);

        builder.HasIndex(u => u.Email)
            .IsUnique()
            .HasDatabaseName(DbIndexes.Identity.IX_USERS_EMAIL);

        builder.HasIndex(u => u.OtpExpiresAtUtc)
            .HasDatabaseName(DbIndexes.Identity.IX_USERS_OTP_EXPIRATION);

        builder.HasIndex(u => u.TelegramChatId)
            .IsUnique()
            .HasFilter($"\"{nameof(User.TelegramChatId)}\" IS NOT NULL")
            .HasDatabaseName(DbIndexes.Identity.IX_USERS_TELEGRAM_CHAT_ID);

        builder.HasIndex(u => u.TelegramLinkToken)
            .HasFilter($"\"{nameof(User.TelegramLinkToken)}\" IS NOT NULL")
            .HasDatabaseName(DbIndexes.Identity.IX_USERS_TELEGRAM_LINK_TOKEN);
    }
}