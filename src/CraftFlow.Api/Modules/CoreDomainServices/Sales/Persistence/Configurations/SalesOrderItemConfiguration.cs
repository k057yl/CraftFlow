using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Persistence.Configurations;

public class SalesOrderItemConfiguration : IEntityTypeConfiguration<SalesOrderItem>
{
    private const string DEFAULT_DISCOUNT_SOURCE = "NONE";

    public void Configure(EntityTypeBuilder<SalesOrderItem> builder)
    {
        builder.ToTable(DbTables.SALES_ORDER_ITEMS, DbSchemas.SALES);
        builder.HasKey(s => s.Id);

        builder.Property(s => s.ProductId).IsRequired();
        builder.Property(s => s.StockLotId).IsRequired(false);
        builder.Property(s => s.Quantity).HasPrecision(18, 4).IsRequired();
        builder.Property(s => s.FulfilledQuantity).HasPrecision(18, 4).HasDefaultValue(0m).IsRequired();
        builder.Property(s => s.UnitPrice).HasPrecision(18, 4).IsRequired();
        builder.Property(s => s.DiscountPercentage).HasPrecision(5, 2).HasDefaultValue(0m);
        builder.Property(s => s.DiscountSource).IsRequired().HasMaxLength(32).HasDefaultValue(DEFAULT_DISCOUNT_SOURCE);
        builder.Property(s => s.LineTotalAmount).HasPrecision(18, 4).IsRequired();

        builder.Ignore(s => s.RemainingQuantity);

        builder.HasIndex(s => s.SalesOrderId).HasDatabaseName(DbIndexes.Sales.IX_SALES_ORDER_ITEMS_ORDER);
    }
}