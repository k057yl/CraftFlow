using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Persistence.Configurations;

public sealed class MeatAgingLotConfiguration : IEntityTypeConfiguration<MeatAgingLot>
{
    private const int BATCH_NUMBER_MAX_LENGTH = 100;
    private const string WEIGHT_PRECISION = "numeric(18,3)";

    public void Configure(EntityTypeBuilder<MeatAgingLot> builder)
    {
        builder.ToTable(DbTables.MEAT_AGING_LOTS, DbSchemas.MEAT_PROCESSING);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.ProductionBatchId).IsRequired();
        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.MeatAgingChamberId).IsRequired();
        builder.Property(x => x.StorageLocationId);

        builder.Property(x => x.BatchNumber).IsRequired().HasMaxLength(BATCH_NUMBER_MAX_LENGTH);
        builder.Property(x => x.InitialQuantityKg).HasColumnType(WEIGHT_PRECISION);
        builder.Property(x => x.State).IsRequired();
        builder.Property(x => x.PlacedAt).IsRequired();
        builder.Property(x => x.TargetReleaseDate).IsRequired();
        builder.Property(x => x.ActualReleaseDate);

        builder.Ignore(x => x.UnitsCount);
        builder.Ignore(x => x.CurrentQuantityKg);
        builder.Ignore(x => x.ShrinkagePercentage);

        builder.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(i => i.MeatAgingLotId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.Readings)
            .WithOne()
            .HasForeignKey(r => r.MeatAgingLotId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Readings)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => x.TenantId);
        builder.HasIndex(x => x.ProductionBatchId);
        builder.HasIndex(x => x.MeatAgingChamberId);
    }
}