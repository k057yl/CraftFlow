using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Persistence.Configurations;

public sealed class MeatReadingConfiguration : IEntityTypeConfiguration<MeatReading>
{
    public void Configure(EntityTypeBuilder<MeatReading> builder)
    {
        builder.ToTable(DbTables.MEAT_READINGS, DbSchemas.MEAT_PROCESSING);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.RecordedAt).IsRequired();
        builder.Property(x => x.CurrentWeightKg).HasPrecision(18, 4);
        builder.Property(x => x.Temperature).HasPrecision(5, 2);
        builder.Property(x => x.HumidityPercentage).HasPrecision(5, 2);
        builder.Property(x => x.TurnedOrSmoked).IsRequired();
        builder.Property(x => x.SensoryNotes).HasMaxLength(500);

        builder.HasIndex(x => new { x.MeatBatchId, x.RecordedAt })
            .HasDatabaseName(DbIndexes.MeatProcessing.IX_MEAT_READINGS_BATCH_RECORDED_AT);
    }
}