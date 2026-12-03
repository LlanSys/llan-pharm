using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class PrescriptionEvidenceConfiguration : IEntityTypeConfiguration<PrescriptionEvidence>
{
    public void Configure(EntityTypeBuilder<PrescriptionEvidence> builder)
    {
        builder.ToTable("PrescriptionEvidence", "operations", table =>
            table.HasCheckConstraint("CK_PrescriptionEvidence_Length", "\"Length\" > 0 AND \"Length\" <= 2097152"));

        builder.HasKey(x => x.Id);
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.Property(x => x.ContentType).HasMaxLength(40);
        builder.Property(x => x.Checksum).HasMaxLength(64);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);
        builder.Property(x => x.ScanEngine).HasMaxLength(128);
        builder.Property(x => x.ScanDefinitions).HasMaxLength(64);
        builder.HasIndex(x => new { x.TenantId, x.OperationId }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.IntakeId, x.CreatedAt, x.Id });
        builder.HasOne<PrescriptionIntake>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.IntakeId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
