using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Persistence.Configurations;

public sealed class MeatBatchConfiguration : IEntityTypeConfiguration<MeatBatch>
{
    public void Configure(EntityTypeBuilder<MeatBatch> builder)
    {
        builder.ToTable(DbTables.MEAT_BATCHES, DbSchemas.MEAT_PROCESSING);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ResponsibleUserId);
        builder.Property(x => x.BatchNumber).HasMaxLength(100).IsRequired();
        builder.Property(x => x.RecipeName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.RawMeatWeightKg).HasPrecision(18, 4);
        builder.Property(x => x.SaltPercentage).HasPrecision(6, 2);
        builder.Property(x => x.NitriteSaltPercentage).HasPrecision(6, 2);
        builder.Property(x => x.CurrentWeightKg).HasPrecision(18, 4);
        builder.Property(x => x.TargetTemperature).HasPrecision(5, 2);
        builder.Property(x => x.TargetHumidityPercentage).HasPrecision(5, 2);
        builder.Property(x => x.ChamberOrHookInfo).HasMaxLength(200);
        builder.Property(x => x.TargetDurationMinutes).IsRequired();
        builder.Property(x => x.Stage).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(x => x.NotificationStage).HasConversion<int>().IsRequired();
        builder.Property(x => x.ActualOutputQuantity).HasPrecision(18, 4);
        builder.Property(x => x.OverheadPercentage).HasPrecision(6, 2);
        builder.Property(x => x.DiscardReason).HasMaxLength(500);

        builder.Ignore(x => x.CalculatedTotalSaltGrams);
        builder.Ignore(x => x.ShrinkagePercentage);

        builder.HasMany(x => x.Readings)
            .WithOne()
            .HasForeignKey(r => r.MeatBatchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Readings).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new { x.TenantId, x.Stage })
            .HasDatabaseName(DbIndexes.MeatProcessing.IX_MEAT_BATCHES_TENANT_STAGE);

        builder.HasMany(x => x.ConsumedIngredients)
            .WithOne()
            .HasForeignKey(c => c.MeatBatchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.ConsumedIngredients).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}