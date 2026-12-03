using LP.Domain.Features.Operations.ProfessionalAccess.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class ProfessionalIdentityConfiguration : IEntityTypeConfiguration<ProfessionalIdentity>
{
    public void Configure(EntityTypeBuilder<ProfessionalIdentity> builder)
    {
        builder.ToTable("ProfessionalIdentity", "operations");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.TenantId, x.Id });
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.Property(x => x.RetiredBy).HasMaxLength(100);
        builder.Property(x => x.RetirementReason).HasMaxLength(1000);
        builder.Property(x => x.ActorId).HasMaxLength(100);
        builder.Property(x => x.Registration).HasMaxLength(100);
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(40);
        builder.HasIndex(x => new { x.TenantId, x.Kind, x.Registration }).IsUnique().HasFilter("\"RetiredAt\" IS NULL");
        builder.HasIndex(x => new { x.TenantId, x.ActorId, x.Kind }).IsUnique().HasFilter("\"RetiredAt\" IS NULL");
    }
}
