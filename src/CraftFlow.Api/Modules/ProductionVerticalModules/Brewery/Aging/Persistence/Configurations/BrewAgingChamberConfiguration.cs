using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Persistence.Configurations;

public sealed class BrewAgingChamberConfiguration : IEntityTypeConfiguration<BrewAgingChamber>
{
    public void Configure(EntityTypeBuilder<BrewAgingChamber> builder)
    {
        builder.ToTable(DbTables.BREW_AGING_CHAMBERS, DbSchemas.BREWERY);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.TargetTemperature).HasPrecision(5, 2).IsRequired();
        builder.Property(x => x.MaxCapacityLiters).HasPrecision(18, 4);

        builder.HasIndex(x => new { x.TenantId, x.Name })
            .HasDatabaseName(DbIndexes.Brewery.IX_BREW_AGING_CHAMBERS_TENANT_NAME);
    }
}