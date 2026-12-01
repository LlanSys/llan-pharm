using LP.Domain.Features.Operations.ProfessionalAccess.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class BranchDutyAssignmentConfiguration : IEntityTypeConfiguration<BranchDutyAssignment>
{
    public void Configure(EntityTypeBuilder<BranchDutyAssignment> builder)
    {
        builder.ToTable("BranchDutyAssignment", "operations", t => { t.HasCheckConstraint("CK_BranchDutyAssignment_0", "\"GrantedAt\" < \"ValidUntil\""); });
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.TenantId, x.Id });
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.HasAlternateKey(x => new { x.TenantId, x.BranchId, x.Id });
        builder.Property(x => x.ActorId).HasMaxLength(100);
        builder.Property(x => x.Duty).HasConversion<string>().HasMaxLength(40);
        builder.Property(x => x.Reason).HasMaxLength(1000);
        builder.Property(x => x.GrantedBy).HasMaxLength(100);
        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.ActorId, x.Duty }).IsUnique().HasFilter("\"RevokedAt\" IS NULL");
        builder.HasOne(x => x.Branch).WithMany().HasForeignKey(x => new { x.TenantId, x.BranchId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.RevokedBy).HasMaxLength(100);
        builder.Property(x => x.RevocationReason).HasMaxLength(1000);
    }
}
