using LP.Domain.Features.Operations.ProfessionalAccess.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class BranchPracticePermitConfiguration : IEntityTypeConfiguration<BranchPracticePermit>
{
    public void Configure(EntityTypeBuilder<BranchPracticePermit> builder)
    {
        builder.ToTable("BranchPracticePermit", "operations", t => { t.HasCheckConstraint("CK_BranchPracticePermit_0", "\"ValidFrom\" < \"ValidUntil\" AND \"Revision\" > 0"); });
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.TenantId, x.Id });
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.HasAlternateKey(x => new { x.TenantId, x.BranchId, x.Id });
        builder.Property(x => x.Premises).HasMaxLength(100);
        builder.Property(x => x.Licence).HasMaxLength(150);
        builder.Property(x => x.Category).HasMaxLength(200);
        builder.Property(x => x.Evidence).HasMaxLength(1000);
        builder.Property(x => x.VerifiedBy).HasMaxLength(100);
        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Revision }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.Premises });
        builder.HasOne<PharmacyBranch>().WithMany().HasForeignKey(x => new { x.TenantId, x.BranchId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.RevokedBy).HasMaxLength(100);
        builder.Property(x => x.RevocationReason).HasMaxLength(1000);
    }
}
