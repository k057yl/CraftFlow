using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Persistence.Configurations;

public sealed class BrewAgingLotConfiguration : IEntityTypeConfiguration<BrewAgingLot>
{
    public void Configure(EntityTypeBuilder<BrewAgingLot> builder)
    {
        builder.ToTable(DbTables.BREW_AGING_LOTS, DbSchemas.BREWERY);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.ProductionBatchId).IsRequired();
        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.AgingChamberId).IsRequired();
        builder.Property(x => x.StorageLocationId);
        builder.Property(x => x.BatchNumber).HasMaxLength(100).IsRequired();
        builder.Property(x => x.InitialQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.State).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(x => x.PlacedAt).IsRequired();
        builder.Property(x => x.TargetReleaseDate).IsRequired();
        builder.Property(x => x.ActualReleaseDate);

        builder.Ignore(x => x.UnitsCount);
        builder.Ignore(x => x.CurrentQuantity);

        builder.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(i => i.BrewAgingLotId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.Readings)
            .WithOne()
            .HasForeignKey(r => r.BrewAgingLotId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Readings).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => x.AgingChamberId)
            .HasDatabaseName(DbIndexes.Brewery.IX_BREW_AGING_LOTS_CHAMBER);

        builder.HasIndex(x => x.ProductionBatchId)
            .HasDatabaseName(DbIndexes.Brewery.IX_BREW_AGING_LOTS_BATCH);

        builder.HasIndex(x => new { x.TenantId, x.State })
            .HasDatabaseName(DbIndexes.Brewery.IX_BREW_AGING_LOTS_TENANT_STATE);
    }
}