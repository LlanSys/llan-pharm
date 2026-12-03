using LP.Domain.Features.Operations.ProfessionalAccess.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class ProfessionalCredentialConfiguration : IEntityTypeConfiguration<ProfessionalCredential>
{
    public void Configure(EntityTypeBuilder<ProfessionalCredential> builder)
    {
        builder.ToTable("ProfessionalCredential", "operations", t => { t.HasCheckConstraint("CK_ProfessionalCredential_0", "\"ValidFrom\" < \"ValidUntil\" AND \"Revision\" > 0"); });
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.TenantId, x.Id });
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.Property(x => x.Licence).HasMaxLength(150);
        builder.Property(x => x.Evidence).HasMaxLength(1000);
        builder.Property(x => x.VerifiedBy).HasMaxLength(100);
        builder.HasIndex(x => new { x.TenantId, x.IdentityId, x.Revision }).IsUnique();
        builder.HasOne(x => x.Identity).WithMany().HasForeignKey(x => new { x.TenantId, x.IdentityId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.RevokedBy).HasMaxLength(100);
        builder.Property(x => x.RevocationReason).HasMaxLength(1000);
    }
}
