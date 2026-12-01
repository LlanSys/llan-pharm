using LP.Domain.Features.Operations.ProfessionalAccess.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class ProfessionalAccessAuditConfiguration : IEntityTypeConfiguration<ProfessionalAccessAudit>
{
    public void Configure(EntityTypeBuilder<ProfessionalAccessAudit> builder)
    {
        builder.ToTable("ProfessionalAccessAudit", "operations");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.TenantId, x.Id });
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.Property(x => x.Kind).HasMaxLength(80);
        builder.Property(x => x.RequestHash).HasMaxLength(64);
        builder.Property(x => x.ActorId).HasMaxLength(100);
        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.OccurredAt, x.Id });
    }
}
