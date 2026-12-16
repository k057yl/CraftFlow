using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Persistence.Configurations;

public sealed class AgingReadingConfiguration : IEntityTypeConfiguration<AgingReading>
{
    private const int NOTES_MAX_LENGTH = 500;

    public void Configure(EntityTypeBuilder<AgingReading> builder)
    {
        builder.ToTable(DbTables.AGING_READINGS, DbSchemas.CHEESE_MAKING);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.AgingLotId).IsRequired();
        builder.Property(x => x.RecordedAt).IsRequired();
        builder.Property(x => x.Temperature).HasPrecision(5, 2);
        builder.Property(x => x.HumidityPercentage).HasPrecision(5, 2);
        builder.Property(x => x.SampleWeightKg).HasPrecision(18, 4);
        builder.Property(x => x.Flipped).IsRequired();
        builder.Property(x => x.WashedOrBrushed).IsRequired();
        builder.Property(x => x.SensoryNotes).HasMaxLength(NOTES_MAX_LENGTH);

        builder.HasIndex(x => new { x.AgingLotId, x.RecordedAt })
            .HasDatabaseName(DbIndexes.Aging.IX_AGING_READINGS_LOT_RECORDED_AT);
    }
}