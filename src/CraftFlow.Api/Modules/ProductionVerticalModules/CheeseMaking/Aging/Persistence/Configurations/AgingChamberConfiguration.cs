using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Persistence.Configurations;

public sealed class AgingChamberConfiguration : IEntityTypeConfiguration<CheeseAgingChamber>
{
    public void Configure(EntityTypeBuilder<CheeseAgingChamber> builder)
    {
        builder.ToTable(DbTables.CHEESE_AGING_CHAMBERS, DbSchemas.CHEESE_MAKING);

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Name).HasMaxLength(200).IsRequired();
        builder.Property(c => c.TargetTemperature).HasPrecision(5, 2);
        builder.Property(c => c.TargetHumidity).HasPrecision(5, 2);

        builder.HasIndex(c => new { c.TenantId, c.Name })
            .IsUnique()
            .HasDatabaseName(DbIndexes.CheeseMaking.IX_CHEESE_AGING_CHAMBERS_TENANT_NAME);
    }
}