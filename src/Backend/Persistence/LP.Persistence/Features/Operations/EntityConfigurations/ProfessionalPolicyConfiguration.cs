using LP.Domain.Features.Operations.ProfessionalAccess.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class ProfessionalPolicyConfiguration : IEntityTypeConfiguration<ProfessionalPolicy>
{
    public void Configure(EntityTypeBuilder<ProfessionalPolicy> builder)
    {
        builder.ToTable("ProfessionalPolicy", "operations", t => { t.HasCheckConstraint("CK_ProfessionalPolicy_0", "\"ValidFrom\" < \"ValidUntil\" AND \"Version\" > 0 AND \"Jurisdiction\" = 'KE' AND \"PharmacistActions\" BETWEEN 0 AND 15 AND \"TechnologistActions\" BETWEEN 0 AND 15"); t.HasCheckConstraint("CK_ProfessionalPolicy_1", "(\"ApprovedAt\" IS NULL AND \"ApprovedBy\" IS NULL AND \"ApprovalCredentialId\" IS NULL AND \"ApprovalDutyId\" IS NULL AND \"ApprovalPermitId\" IS NULL AND \"ReviewEvidence\" IS NULL) OR (\"ApprovedAt\" IS NOT NULL AND \"ApprovedBy\" IS NOT NULL AND \"ApprovalCredentialId\" IS NOT NULL AND \"ApprovalDutyId\" IS NOT NULL AND \"ApprovalPermitId\" IS NOT NULL AND \"ReviewEvidence\" IS NOT NULL AND \"ApprovedBy\" <> \"PreparedBy\" AND \"ApprovedBy\" = \"ResponsibleActorId\")"); });
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.TenantId, x.Id });
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.HasAlternateKey(x => new { x.TenantId, x.BranchId, x.Id });
        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Version }).IsUnique();
        builder.Property(x => x.Jurisdiction).HasMaxLength(2);
        builder.Property(x => x.ResponsibleActorId).HasMaxLength(100);
        builder.Property(x => x.Rules).HasMaxLength(16000);
        builder.Property(x => x.Source).HasMaxLength(3000);
        builder.Property(x => x.PreparedBy).HasMaxLength(100);
        builder.Property(x => x.ApprovedBy).HasMaxLength(100);
        builder.Property(x => x.ReviewEvidence).HasMaxLength(1000);
        builder.HasOne<ProfessionalCredential>().WithMany().HasForeignKey(x => new { x.TenantId, x.ApprovalCredentialId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<BranchDutyAssignment>().WithMany().HasForeignKey(x => new { x.TenantId, x.BranchId, x.ApprovalDutyId }).HasPrincipalKey(x => new { x.TenantId, x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<BranchPracticePermit>().WithMany().HasForeignKey(x => new { x.TenantId, x.BranchId, x.ApprovalPermitId }).HasPrincipalKey(x => new { x.TenantId, x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PharmacyBranch>().WithMany().HasForeignKey(x => new { x.TenantId, x.BranchId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.RevokedBy).HasMaxLength(100);
        builder.Property(x => x.RevocationReason).HasMaxLength(1000);
    }
}
