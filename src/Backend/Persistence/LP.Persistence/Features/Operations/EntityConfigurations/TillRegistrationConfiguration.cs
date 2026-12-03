using LP.Domain.Features.Operations.Branches.Entities;
using LP.Domain.Features.Operations.Enrollment.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class TillRegistrationConfiguration : IEntityTypeConfiguration<TillRegistration>
{
    public void Configure(EntityTypeBuilder<TillRegistration> builder)
    {
        builder.ToTable("Tills", "operations");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Name).HasMaxLength(80).IsRequired();
        builder.Property(item => item.TokenHash).HasMaxLength(64).IsRequired();
        builder.Property(item => item.PublicKey).HasMaxLength(200);
        builder.Property(item => item.RevocationReason).HasMaxLength(240);
        builder.HasIndex(item => new { item.TenantId, item.BranchId, item.CreatedAt });
        builder.HasIndex(item => new { item.TenantId, item.InstallationId }).IsUnique();
        builder.HasOne<PharmacyBranch>().WithMany().HasForeignKey(item => new { item.TenantId, item.BranchId })
            .HasPrincipalKey(branch => new { branch.TenantId, branch.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
    }
}
