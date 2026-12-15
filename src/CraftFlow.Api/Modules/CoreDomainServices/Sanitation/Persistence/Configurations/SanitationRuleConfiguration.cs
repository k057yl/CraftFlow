using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Domain;
using CraftFlow.SharedKernel.Enums.Sanitation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Persistence.Configurations;

public class SanitationRuleConfiguration : IEntityTypeConfiguration<SanitationRule>
{
    public void Configure(EntityTypeBuilder<SanitationRule> builder)
    {
        builder.ToTable(DbTables.SANITATION_RULES, DbSchemas.SANITATION);

        builder.HasKey(r => r.Id);

        builder.Property(r => r.RequiredChemicals)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(r => r.TargetType)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(r => r.TriggerType)
            .IsRequired()
            .HasConversion<int>();

        builder.HasIndex(r => new { r.TenantId, r.TargetType, r.TargetId })
            .HasDatabaseName(DbIndexes.Sanitation.IX_SANITATION_RULES_TENANT_TARGET);

        builder.Property(x => x.FacilityZones)
            .IsRequired()
            .HasDefaultValue(FacilitySanitationZone.NONE)
            .HasConversion<int>();
    }
}