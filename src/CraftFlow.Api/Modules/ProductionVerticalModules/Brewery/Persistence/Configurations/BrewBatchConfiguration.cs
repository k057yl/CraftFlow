using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Persistence.Configurations;

public sealed class BrewBatchConfiguration : IEntityTypeConfiguration<BrewBatch>
{
    public void Configure(EntityTypeBuilder<BrewBatch> builder)
    {
        builder.ToTable(DbTables.BREW_BATCHES, DbSchemas.BREWERY);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ResponsibleUserId);
        builder.Property(x => x.BatchNumber).HasMaxLength(100).IsRequired();
        builder.Property(x => x.RecipeName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.PlannedVolumeLiters).HasPrecision(18, 4);
        builder.Property(x => x.OriginalGravityPlato).HasPrecision(5, 2);
        builder.Property(x => x.CurrentGravityPlato).HasPrecision(5, 2);
        builder.Property(x => x.CurrentPh).HasPrecision(4, 2);
        builder.Property(x => x.TargetTemperature).HasPrecision(5, 2);
        builder.Property(x => x.FermenterInfo).HasMaxLength(200);
        builder.Property(x => x.TargetDurationMinutes).IsRequired();
        builder.Property(x => x.Stage).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(x => x.NotificationStage).HasConversion<int>().IsRequired();
        builder.Property(x => x.ActualOutputQuantity).HasPrecision(18, 4);
        builder.Property(x => x.OverheadPercentage).HasPrecision(6, 2);
        builder.Property(x => x.DiscardReason).HasMaxLength(500);

        builder.Ignore(x => x.CalculatedAbv);

        builder.HasMany(x => x.Readings)
            .WithOne()
            .HasForeignKey(r => r.BrewBatchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Readings).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new { x.TenantId, x.Stage })
            .HasDatabaseName(DbIndexes.Brewery.IX_BREW_BATCHES_TENANT_STAGE);

        builder.HasMany(x => x.ConsumedIngredients)
            .WithOne()
            .HasForeignKey(c => c.BrewBatchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.ConsumedIngredients).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}