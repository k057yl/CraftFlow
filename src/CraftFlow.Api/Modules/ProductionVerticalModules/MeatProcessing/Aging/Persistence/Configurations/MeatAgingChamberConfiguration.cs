using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Persistence.Configurations;

public sealed class MeatAgingChamberConfiguration : IEntityTypeConfiguration<MeatAgingChamber>
{
    private const int NAME_MAX_LENGTH = 200;
    private const string TEMP_PRECISION = "numeric(6,2)";
    private const string HUMIDITY_PRECISION = "numeric(6,2)";

    public void Configure(EntityTypeBuilder<MeatAgingChamber> builder)
    {
        builder.ToTable(DbTables.MEAT_AGING_CHAMBERS, DbSchemas.MEAT_PROCESSING);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.Name).IsRequired().HasMaxLength(NAME_MAX_LENGTH);
        builder.Property(x => x.TargetTemperature).HasColumnType(TEMP_PRECISION);
        builder.Property(x => x.TargetHumidity).HasColumnType(HUMIDITY_PRECISION);

        builder.HasIndex(x => x.TenantId);
    }
}