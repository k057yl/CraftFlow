using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Persistence.Configurations;

public sealed class MeatBatchConfiguration : IEntityTypeConfiguration<MeatBatch>
{
    private const int BATCH_NUMBER_MAX_LENGTH = 100;
    private const int RECIPE_NAME_MAX_LENGTH = 200;
    private const int CHAMBER_INFO_MAX_LENGTH = 200;
    private const int STAGE_MAX_LENGTH = 40;
    private const int DISCARD_REASON_MAX_LENGTH = 500;

    public void Configure(EntityTypeBuilder<MeatBatch> builder)
    {
        builder.ToTable(DbTables.MEAT_BATCHES, DbSchemas.MEAT_PROCESSING);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ResponsibleUserId);
        builder.Property(x => x.BatchNumber).HasMaxLength(BATCH_NUMBER_MAX_LENGTH).IsRequired();
        builder.Property(x => x.RecipeName).HasMaxLength(RECIPE_NAME_MAX_LENGTH).IsRequired();
        builder.Property(x => x.RawMeatWeightKg).HasPrecision(18, 4);
        builder.Property(x => x.CurrentWeightKg).HasPrecision(18, 4);
        builder.Property(x => x.ChamberOrHookInfo).HasMaxLength(CHAMBER_INFO_MAX_LENGTH);
        builder.Property(x => x.TargetDurationMinutes).IsRequired();
        builder.Property(x => x.Stage).HasConversion<string>().HasMaxLength(STAGE_MAX_LENGTH).IsRequired();
        builder.Property(x => x.NotificationStage).HasConversion<int>().IsRequired();
        builder.Property(x => x.ActualOutputQuantity).HasPrecision(18, 4);
        builder.Property(x => x.OverheadPercentage).HasPrecision(6, 2);
        builder.Property(x => x.DiscardReason).HasMaxLength(DISCARD_REASON_MAX_LENGTH);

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