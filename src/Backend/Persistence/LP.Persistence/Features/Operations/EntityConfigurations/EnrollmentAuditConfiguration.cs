using LP.Domain.Features.Operations.Branches.Entities;
using LP.Domain.Features.Operations.Enrollment.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class EnrollmentAuditConfiguration : IEntityTypeConfiguration<EnrollmentAudit>
{
    public void Configure(EntityTypeBuilder<EnrollmentAudit> builder)
    {
        builder.ToTable("EnrollmentAudits", "operations");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Action).HasMaxLength(40).IsRequired();
        builder.Property(item => item.ActorId).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(240);
        builder.HasIndex(item => new { item.TenantId, item.OccurredAt, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
    }
}
