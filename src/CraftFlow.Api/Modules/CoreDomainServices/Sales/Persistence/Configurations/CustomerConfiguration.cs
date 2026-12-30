using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using CraftFlow.SharedKernel.Enums.Common;
using CraftFlow.SharedKernel.Enums.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Persistence.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable(DbTables.CUSTOMERS, DbSchemas.SALES);

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).IsRequired().HasMaxLength(200);
        builder.Property(c => c.ContactPerson).HasMaxLength(150);
        builder.Property(c => c.Phone).HasMaxLength(50);
        builder.Property(c => c.Email).HasMaxLength(150);
        builder.Property(c => c.LegalName).HasMaxLength(250);
        builder.Property(c => c.TaxId).HasMaxLength(50);
        builder.Property(c => c.DeliveryAddress).HasMaxLength(500);
        builder.Property(c => c.Notes).HasMaxLength(1000);

        builder.Property(c => c.PersonalDiscountPercentage).HasPrecision(5, 2).HasDefaultValue(0m);
        builder.Property(c => c.TotalSpentAmount).HasPrecision(18, 4).HasDefaultValue(0m);

        builder.Property(c => c.Tier).HasConversion<int>().HasDefaultValue(CustomerTier.STANDARD).IsRequired();
        builder.Property(c => c.Channel).HasConversion<int>().HasDefaultValue(SalesChannel.RETAIL).IsRequired();
        builder.Property(c => c.PaymentTerms).HasConversion<int>().HasDefaultValue(PaymentTerms.ON_DELIVERY).IsRequired();

        builder.Property(c => c.DebtAmount).HasPrecision(18, 4).HasDefaultValue(0m).IsRequired();
        builder.Property(c => c.CreditLimit).HasPrecision(18, 4).HasDefaultValue(0m).IsRequired();
        builder.Property(c => c.OpenInvoicesCount).HasDefaultValue(0).IsRequired();
        builder.Property(c => c.MaxOpenInvoices).HasDefaultValue(0).IsRequired();
        builder.Property(c => c.BlockMode).HasConversion<int>().HasDefaultValue(BlockMode.NONE).IsRequired();
        builder.Property(c => c.BlockReason).HasMaxLength(500);

        builder.HasIndex(c => new { c.TenantId, c.Name })
            .HasDatabaseName(DbIndexes.Sales.IX_CUSTOMERS_TENANT_NAME);
    }
}