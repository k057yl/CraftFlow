using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Persistence.Configurations;

public class SalesOrderConfiguration : IEntityTypeConfiguration<SalesOrder>
{
    public void Configure(EntityTypeBuilder<SalesOrder> builder)
    {
        builder.ToTable(DbTables.SALES_ORDERS, DbSchemas.SALES);

        builder.HasKey(o => o.Id);

        builder.Property(o => o.SubtotalAmount).HasPrecision(18, 4);
        builder.Property(o => o.DiscountAmount).HasPrecision(18, 4);
        builder.Property(o => o.TotalAmount).HasPrecision(18, 4);
        builder.Property(o => o.Status).HasConversion<int>();

        builder.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(i => i.SalesOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(o => o.CustomerId)
            .HasDatabaseName(DbIndexes.Sales.IX_SALES_ORDERS_CUSTOMER);

        builder.HasIndex(o => new { o.TenantId, o.Status })
            .HasDatabaseName(DbIndexes.Sales.IX_SALES_ORDERS_TENANT_STATUS);
    }
}