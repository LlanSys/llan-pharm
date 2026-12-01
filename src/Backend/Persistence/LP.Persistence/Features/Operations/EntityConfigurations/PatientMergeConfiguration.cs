using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class PatientMergeConfiguration : IEntityTypeConfiguration<PatientMerge>
{
    public void Configure(EntityTypeBuilder<PatientMerge> builder)
    {
        builder.ToTable("PatientMerge", "operations", t =>
            t.HasCheckConstraint("CK_PatientMerge_DifferentRecords", "\"SourceId\" <> \"TargetId\""));

        builder.HasKey(x => x.Id);
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.HasIndex(x => new { x.TenantId, x.OperationId }).IsUnique();
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.HasOne<PatientRecord>().WithOne(x => x.Merge)
            .HasForeignKey<PatientMerge>(x => new { x.TenantId, x.SourceId })
            .HasPrincipalKey<PatientRecord>(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<PatientRecord>().WithMany().HasForeignKey(x => new { x.TenantId, x.TargetId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
