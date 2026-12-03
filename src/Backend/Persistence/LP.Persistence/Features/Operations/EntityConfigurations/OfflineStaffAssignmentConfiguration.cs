using LP.Domain.Features.Operations.StockJournal.Entities;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class OfflineStaffAssignmentConfiguration : IEntityTypeConfiguration<OfflineStaffAssignment>
{
    public void Configure(EntityTypeBuilder<OfflineStaffAssignment> builder)
    {
        builder.ToTable("OfflineStaffAssignment", "operations");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.TenantId, x.Id });
        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.ActorId }).IsUnique().HasFilter("\"RevokedAt\" IS NULL");
        builder.Property(x => x.ActorId).HasMaxLength(100);
        builder.Property(x => x.Reason).HasMaxLength(1000);
        builder.Property(x => x.RevokedBy).HasMaxLength(100);
        builder.Property(x => x.RevocationReason).HasMaxLength(1000);
        builder.HasOne<PharmacyBranch>().WithMany().HasForeignKey(x => new { x.TenantId, x.BranchId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
    }
}
