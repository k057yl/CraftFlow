using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Domain;
using CraftFlow.SharedKernel.Enums.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Persistence.Configurations;

public sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable(DbTables.SUPPLIERS, DbSchemas.PURCHASING);

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(s => s.LegalName)
            .HasMaxLength(250);

        builder.Property(s => s.TaxId)
            .HasMaxLength(20);

        builder.Property(s => s.Phone)
            .HasMaxLength(50);

        builder.Property(s => s.Email)
            .HasMaxLength(100);

        builder.Property(s => s.Address)
            .HasMaxLength(500);

        builder.Property(s => s.Notes)
            .HasMaxLength(1000);

        builder.Property(s => s.PaymentTerms)
            .HasConversion<int>()
            .HasDefaultValue(PaymentTerms.ON_DELIVERY)
            .IsRequired();

        builder.Property(s => s.DebtAmount)
            .HasPrecision(18, 4)
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(s => s.CreditLimit)
            .HasPrecision(18, 4)
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(s => s.OpenInvoicesCount)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(s => s.MaxOpenInvoices)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(s => s.BlockMode)
            .HasConversion<int>()
            .HasDefaultValue(BlockMode.NONE)
            .IsRequired();

        builder.Property(s => s.BlockReason)
            .HasMaxLength(500);
    }
}