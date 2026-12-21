using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Persistence.Configurations;

public sealed class CheeseReadingConfiguration : IEntityTypeConfiguration<CheeseReading>
{
    private const int SENSORY_NOTES_MAX_LENGTH = 500;

    public void Configure(EntityTypeBuilder<CheeseReading> builder)
    {
        builder.ToTable(DbTables.CHEESE_READINGS, DbSchemas.CHEESE_MAKING);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.RecordedAt).IsRequired();
        builder.Property(x => x.Temperature).HasPrecision(5, 2);
        builder.Property(x => x.Ph).HasPrecision(4, 2);
        builder.Property(x => x.AcidityTurner).HasPrecision(5, 2);
        builder.Property(x => x.RennetAddedOrCurdCut).IsRequired();
        builder.Property(x => x.SensoryNotes).HasMaxLength(SENSORY_NOTES_MAX_LENGTH);

        builder.HasIndex(x => new { x.CheeseBatchId, x.RecordedAt })
            .HasDatabaseName(DbIndexes.CheeseMaking.IX_CHEESE_READINGS_BATCH_RECORDED_AT);
    }
}