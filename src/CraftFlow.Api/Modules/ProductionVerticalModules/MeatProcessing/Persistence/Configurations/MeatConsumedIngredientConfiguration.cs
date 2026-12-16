using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Persistence.Configurations;

public sealed class MeatConsumedIngredientConfiguration : IEntityTypeConfiguration<MeatConsumedIngredient>
{
    public void Configure(EntityTypeBuilder<MeatConsumedIngredient> builder)
    {
        builder.ToTable(DbTables.MEAT_CONSUMED_INGREDIENTS, DbSchemas.MEAT_PROCESSING);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.MeatBatchId).IsRequired();
        builder.Property(x => x.StockLotId).IsRequired();
        builder.Property(x => x.RawMaterialId).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 4).IsRequired();

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName(DbIndexes.MeatProcessing.IX_MEAT_CONSUMED_INGREDIENTS_TENANT);

        builder.HasIndex(x => x.MeatBatchId)
            .HasDatabaseName(DbIndexes.MeatProcessing.IX_MEAT_CONSUMED_INGREDIENTS_BATCH);
    }
}