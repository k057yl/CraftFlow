using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Persistence.Configurations;

public class SalesPromoConfiguration : IEntityTypeConfiguration<SalesPromo>
{
    public void Configure(EntityTypeBuilder<SalesPromo> builder)
    {
        builder.ToTable(DbTables.SALES_PROMOS, DbSchemas.SALES);

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
        builder.Property(p => p.DiscountPercentage).HasPrecision(5, 2).IsRequired();
        builder.Property(p => p.StartsAtUtc).IsRequired();
        builder.Property(p => p.EndsAtUtc).IsRequired();

        builder.HasIndex(p => new { p.TenantId, p.IsActive, p.StartsAtUtc, p.EndsAtUtc })
            .HasDatabaseName(DbIndexes.Sales.IX_SALES_PROMOS_TENANT_ACTIVE_DATES);
    }
}