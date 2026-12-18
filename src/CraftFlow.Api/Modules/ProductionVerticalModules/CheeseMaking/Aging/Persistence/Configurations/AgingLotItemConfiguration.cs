using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Persistence.Configurations;

public sealed class AgingLotItemConfiguration : IEntityTypeConfiguration<CheeseAgingLotItem>
{
    public void Configure(EntityTypeBuilder<CheeseAgingLotItem> builder)
    {
        builder.ToTable(DbTables.CHEESE_AGING_READINGS, DbSchemas.CHEESE_MAKING);

        builder.HasKey(i => i.Id);

        builder.Property(i => i.AgingLotId)
            .IsRequired();

        builder.Property(i => i.ItemNumber)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(i => i.InitialWeight)
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(i => i.CurrentWeight)
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(i => i.State)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(i => i.DiscardReason)
            .HasMaxLength(500)
            .IsRequired(false);

        builder.HasIndex(i => i.AgingLotId).HasDatabaseName(DbIndexes.CheeseMaking.IX_CHEESE_AGING_READINGS_LOT_RECORDED_AT);
    }
}