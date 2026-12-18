using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Persistence.Configurations;

public sealed class BrewAgingReadingConfiguration : IEntityTypeConfiguration<BrewAgingReading>
{
    public void Configure(EntityTypeBuilder<BrewAgingReading> builder)
    {
        builder.ToTable(DbTables.BREW_AGING_READINGS, DbSchemas.BREWERY);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.BrewAgingLotId).IsRequired();
        builder.Property(x => x.RecordedAt).IsRequired();
        builder.Property(x => x.Temperature).HasPrecision(5, 2);
        builder.Property(x => x.GravityPlato).HasPrecision(5, 2);
        builder.Property(x => x.Ph).HasPrecision(4, 2);
        builder.Property(x => x.PressureBar).HasPrecision(5, 2);
        builder.Property(x => x.SensoryNotes).HasMaxLength(500);

        builder.HasIndex(x => new { x.BrewAgingLotId, x.RecordedAt })
            .HasDatabaseName(DbIndexes.Brewery.IX_BREW_AGING_READINGS_LOT_RECORDED_AT);
    }
}