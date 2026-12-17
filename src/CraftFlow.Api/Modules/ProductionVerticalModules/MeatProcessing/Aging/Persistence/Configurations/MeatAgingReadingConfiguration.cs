using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Persistence.Configurations;

public sealed class MeatAgingReadingConfiguration : IEntityTypeConfiguration<MeatAgingReading>
{
    private const int NOTES_MAX_LENGTH = 1000;
    private const string TEMP_PRECISION = "numeric(6,2)";
    private const string HUMIDITY_PRECISION = "numeric(6,2)";
    private const string WEIGHT_PRECISION = "numeric(18,3)";

    public void Configure(EntityTypeBuilder<MeatAgingReading> builder)
    {
        builder.ToTable(DbTables.MEAT_AGING_READINGS, DbSchemas.MEAT_PROCESSING);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.MeatAgingLotId).IsRequired();
        builder.Property(x => x.RecordedAt).IsRequired();
        builder.Property(x => x.Temperature).HasColumnType(TEMP_PRECISION);
        builder.Property(x => x.HumidityPercentage).HasColumnType(HUMIDITY_PRECISION);
        builder.Property(x => x.SampleWeightKg).HasColumnType(WEIGHT_PRECISION);
        builder.Property(x => x.Turned).IsRequired();
        builder.Property(x => x.Smoked).IsRequired();
        builder.Property(x => x.SensoryNotes).HasMaxLength(NOTES_MAX_LENGTH);

        builder.HasIndex(x => x.MeatAgingLotId);
    }
}