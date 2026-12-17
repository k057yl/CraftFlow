using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Persistence.Configurations;

public sealed class MeatAgingLotItemConfiguration : IEntityTypeConfiguration<MeatAgingLotItem>
{
    private const int ITEM_NUMBER_MAX_LENGTH = 120;
    private const int REASON_MAX_LENGTH = 500;
    private const string WEIGHT_PRECISION = "numeric(18,3)";

    public void Configure(EntityTypeBuilder<MeatAgingLotItem> builder)
    {
        builder.ToTable(DbTables.MEAT_AGING_LOT_ITEMS, DbSchemas.MEAT_PROCESSING);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.MeatAgingLotId).IsRequired();
        builder.Property(x => x.ItemNumber).IsRequired().HasMaxLength(ITEM_NUMBER_MAX_LENGTH);
        builder.Property(x => x.InitialWeightKg).HasColumnType(WEIGHT_PRECISION);
        builder.Property(x => x.CurrentWeightKg).HasColumnType(WEIGHT_PRECISION);
        builder.Property(x => x.State).IsRequired();
        builder.Property(x => x.DiscardReason).HasMaxLength(REASON_MAX_LENGTH);

        builder.HasIndex(x => x.MeatAgingLotId);
    }
}