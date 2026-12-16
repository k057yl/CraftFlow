using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Persistence.Configurations;

public sealed class BrewConsumedIngredientConfiguration : IEntityTypeConfiguration<BrewConsumedIngredient>
{
    public void Configure(EntityTypeBuilder<BrewConsumedIngredient> builder)
    {
        builder.ToTable(DbTables.BREW_CONSUMED_INGREDIENTS, DbSchemas.BREWERY);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.BrewBatchId).IsRequired();
        builder.Property(x => x.StockLotId).IsRequired();
        builder.Property(x => x.RawMaterialId).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 4).IsRequired();

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName(DbIndexes.Brewery.IX_BREW_CONSUMED_INGREDIENTS_TENANT);

        builder.HasIndex(x => x.BrewBatchId)
            .HasDatabaseName(DbIndexes.Brewery.IX_BREW_CONSUMED_INGREDIENTS_BATCH);
    }
}