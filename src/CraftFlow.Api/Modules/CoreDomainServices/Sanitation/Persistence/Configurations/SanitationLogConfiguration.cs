using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Domain;
using CraftFlow.SharedKernel.Enums.Sanitation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Persistence.Configurations;

public class SanitationLogConfiguration : IEntityTypeConfiguration<SanitationLog>
{
    public void Configure(EntityTypeBuilder<SanitationLog> builder)
    {
        builder.ToTable(DbTables.SANITATION_LOGS, DbSchemas.SANITATION);

        builder.HasKey(l => l.Id);

        builder.Property(l => l.TargetType)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(l => l.ChemicalsUsed)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(l => l.Notes)
            .HasMaxLength(1000);

        builder.Property(l => l.VerificationNotes)
            .HasMaxLength(1000);

        builder.HasIndex(l => new { l.TenantId, l.TaskId })
            .HasDatabaseName(DbIndexes.Sanitation.IX_SANITATION_LOGS_TENANT_TASK);

        builder.HasIndex(l => new { l.TenantId, l.TargetType, l.TargetId })
            .HasDatabaseName(DbIndexes.Sanitation.IX_SANITATION_LOGS_TENANT_TARGET);

        builder.Property(x => x.FacilityZones)
            .IsRequired()
            .HasDefaultValue(FacilitySanitationZone.NONE)
            .HasConversion<int>();
    }
}