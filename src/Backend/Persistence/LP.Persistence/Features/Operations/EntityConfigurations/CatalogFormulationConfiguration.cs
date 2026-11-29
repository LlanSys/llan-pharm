using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;
internal sealed class CatalogFormulationConfiguration : IEntityTypeConfiguration<CatalogFormulation>
{
    public void Configure(EntityTypeBuilder<CatalogFormulation> builder)
    {
        builder.ToTable("CatalogFormulation", "operations", table => table.HasCheckConstraint("CK_CatalogFormulation_Invariant", @"(""VerifiedBy"" IS NULL OR ""VerifiedBy"" <> ""CreatedBy"")"));
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Name).HasMaxLength(160);
        builder.Property(item => item.DosageForm).HasMaxLength(80);
        builder.Property(item => item.Route).HasMaxLength(80);
        builder.Property(item => item.Release).HasMaxLength(80);
        builder.Property(item => item.Source).HasMaxLength(160);
        builder.Property(item => item.SourceVersion).HasMaxLength(80);
        builder.Property(item => item.PermittedUse).HasMaxLength(240);
        builder.Property(item => item.VerificationEvidence).HasMaxLength(240);
        builder.Property(item => item.VerifiedBy).HasMaxLength(100);
        builder.HasMany(item => item.Components).WithOne().HasForeignKey(item => new { item.TenantId, item.FormulationId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(item => item.Components).AutoInclude();
    }
}
