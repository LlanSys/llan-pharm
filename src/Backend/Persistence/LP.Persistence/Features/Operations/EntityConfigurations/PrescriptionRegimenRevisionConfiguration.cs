using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class PrescriptionRegimenRevisionConfiguration : IEntityTypeConfiguration<PrescriptionRegimenRevision>
{
    public void Configure(EntityTypeBuilder<PrescriptionRegimenRevision> builder)
    {
        builder.ToTable("PrescriptionRegimenRevision", "operations", table =>
            table.HasCheckConstraint("CK_PrescriptionRegimenRevision_Positive", "\"Revision\" > 0"));

        builder.HasKey(x => x.Id);
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.Property(x => x.ReviewedBy).HasMaxLength(100);
        builder.HasIndex(x => new { x.TenantId, x.OperationId }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.ReviewOperationId }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.IntakeId, x.LineId, x.Revision }).IsUnique();
        builder.HasOne<PrescriptionIntake>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.IntakeId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
