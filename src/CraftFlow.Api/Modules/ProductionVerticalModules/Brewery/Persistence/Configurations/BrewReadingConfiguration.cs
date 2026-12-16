using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Persistence.Configurations;

public sealed class BrewReadingConfiguration : IEntityTypeConfiguration<BrewReading>
{
    public void Configure(EntityTypeBuilder<BrewReading> builder)
    {
        builder.ToTable(DbTables.BREW_READINGS, DbSchemas.BREWERY);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.RecordedAt).IsRequired();
        builder.Property(x => x.GravityPlato).HasPrecision(5, 2);
        builder.Property(x => x.Ph).HasPrecision(4, 2);
        builder.Property(x => x.Temperature).HasPrecision(5, 2);
        builder.Property(x => x.PressureBar).HasPrecision(5, 2);
        builder.Property(x => x.DryHoppedOrTransferred).IsRequired();
        builder.Property(x => x.SensoryNotes).HasMaxLength(500);

        builder.HasIndex(x => new { x.BrewBatchId, x.RecordedAt })
            .HasDatabaseName(DbIndexes.Brewery.IX_BREW_READINGS_BATCH_RECORDED_AT);
    }
}