using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Persistence.Configurations;

public sealed class BrewAgingLotItemConfiguration : IEntityTypeConfiguration<BrewAgingLotItem>
{
    public void Configure(EntityTypeBuilder<BrewAgingLotItem> builder)
    {
        builder.ToTable(DbTables.BREW_AGING_LOT_ITEMS, DbSchemas.BREWERY);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.BrewAgingLotId).IsRequired();
        builder.Property(x => x.ItemNumber).HasMaxLength(120).IsRequired();
        builder.Property(x => x.InitialVolume).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.CurrentVolume).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.State).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(x => x.DiscardReason).HasMaxLength(500);

        builder.HasIndex(x => x.BrewAgingLotId)
            .HasDatabaseName(DbIndexes.Brewery.IX_BREW_AGING_LOT_ITEMS_LOT);
    }
}