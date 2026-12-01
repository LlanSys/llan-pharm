using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using LP.Domain.Features.Operations.ProfessionalAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class PrescriptionSupplyRuleConfiguration : IEntityTypeConfiguration<PrescriptionSupplyRule>
{
    public void Configure(EntityTypeBuilder<PrescriptionSupplyRule> builder)
    {
        builder.ToTable("PrescriptionSupplyRule", "operations", table =>
            table.HasCheckConstraint("CK_PrescriptionSupplyRule_Scope",
                "\"Revision\" > 0 AND (\"Classification\" = 'Routine' OR (\"Classification\" IN ('Restricted', 'Excluded') AND NOT \"AllowPartial\"))"));

        builder.HasKey(x => x.Id);
        builder.Property(x => x.CatalogVersion).HasDefaultValue(1);
        builder.HasIndex(x => new { x.TenantId, x.OperationId }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.PolicyId, x.ProductId, x.Revision }).IsUnique();
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.Property(x => x.Classification).HasMaxLength(20);
        builder.Property(x => x.SourceVersion).HasMaxLength(400);
        builder.Property(x => x.EvidenceReference).HasMaxLength(200);
        builder.HasOne<ProfessionalPolicy>().WithMany().HasForeignKey(x => new { x.TenantId, x.BranchId, x.PolicyId })
            .HasPrincipalKey(x => new { x.TenantId, x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
