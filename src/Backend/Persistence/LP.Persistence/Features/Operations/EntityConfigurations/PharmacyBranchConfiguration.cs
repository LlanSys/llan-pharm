using LP.Domain.Features.Operations.Branches.Entities;
using LP.Domain.Features.Operations.Enrollment.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class PharmacyBranchConfiguration : IEntityTypeConfiguration<PharmacyBranch>
{
    public void Configure(EntityTypeBuilder<PharmacyBranch> builder)
    {
        builder.ToTable("Branches", "operations");
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.Code).HasMaxLength(20).IsRequired();
        builder.Property(item => item.Name).HasMaxLength(120).IsRequired();
        builder.HasIndex(item => new { item.TenantId, item.Code }).IsUnique();
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
    }
}
