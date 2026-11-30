using LP.Domain.Features.Operations.StockJournal.Entities;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class OfflineStaffAuthorityConfiguration : IEntityTypeConfiguration<OfflineStaffAuthority>
{
    public void Configure(EntityTypeBuilder<OfflineStaffAuthority> builder)
    {
        builder.ToTable("OfflineStaffAuthority", "operations", t => t.HasCheckConstraint("CK_OfflineStaffAuthority_Lifetime", "\"ExpiresAt\" > \"IssuedAt\" AND \"ExpiresAt\" <= \"IssuedAt\" + INTERVAL '12 hours'"));
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.TenantId, x.WindowId, x.Id });
        builder.HasIndex(x => new { x.TenantId, x.WindowId, x.ActorId });
        builder.Property(x => x.ActorId).HasMaxLength(100);
        builder.Property(x => x.PublicKey).HasMaxLength(200);
        builder.Property(x => x.Canonical).HasMaxLength(2000);
        builder.HasOne<OfflineStaffAssignment>().WithMany().HasForeignKey(x => new { x.TenantId, x.AssignmentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StockAuthorityWindow>().WithMany().HasForeignKey(x => new { x.TenantId, x.WindowId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.KeyId).HasMaxLength(80);
        builder.Property(x => x.Payload).HasMaxLength(12000);
        builder.Property(x => x.Signature).HasMaxLength(100);
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
    }
}
