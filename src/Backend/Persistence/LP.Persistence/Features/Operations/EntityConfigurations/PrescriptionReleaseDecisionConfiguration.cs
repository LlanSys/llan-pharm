using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class PrescriptionReleaseDecisionConfiguration : IEntityTypeConfiguration<PrescriptionReleaseDecision>
{
    public void Configure(EntityTypeBuilder<PrescriptionReleaseDecision> builder)
    {
        builder.ToTable("PrescriptionReleaseDecision", "operations", table =>
            table.HasCheckConstraint("CK_PrescriptionReleaseDecision_Quantity",
                "\"Sequence\" > 0 AND \"Quantity\" BETWEEN 0 AND 1000000"));

        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.TenantId, x.OperationId }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.IntakeId, x.LineId, x.Sequence }).IsUnique();
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.HasOne<PrescriptionRegimenRevision>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.IntakeId, x.LineId, x.RegimenRevisionId })
            .HasPrincipalKey(x => new { x.TenantId, x.IntakeId, x.LineId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
