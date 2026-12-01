using LP.Domain.Features.Operations.Branches.Entities;
using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class PrescriptionIntakeConfiguration : IEntityTypeConfiguration<PrescriptionIntake>
{
    public void Configure(EntityTypeBuilder<PrescriptionIntake> builder)
    {
        builder.ToTable("PrescriptionIntake", "operations");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.TenantId, x.Id });
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.HasIndex(x => new { x.TenantId, x.OperationId }).IsUnique();
        builder.Property(x => x.Source).HasMaxLength(20);
        builder.Property(x => x.Prescriber).HasMaxLength(160);
        builder.Property(x => x.PrescriberReference).HasMaxLength(120);
        builder.HasOne(x => x.Patient).WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<PharmacyBranch>().WithMany().HasForeignKey(x => new { x.TenantId, x.BranchId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.PatientId, x.CreatedAt, x.Id });
    }
}
