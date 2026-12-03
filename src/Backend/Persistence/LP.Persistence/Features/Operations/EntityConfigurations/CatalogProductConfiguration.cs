using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;
internal sealed class CatalogProductConfiguration : IEntityTypeConfiguration<CatalogProduct>
{
    public void Configure(EntityTypeBuilder<CatalogProduct> builder)
    {
        builder.ToTable("CatalogProduct", "operations", table =>
        {
            table.HasCheckConstraint("CK_CatalogProduct_Invariant", @"(""ApprovedBy"" IS NULL OR ""ApprovedBy"" <> ""CreatedBy"")");
            table.HasCheckConstraint("CK_CatalogProduct_Lifecycle", """
                "Version" > 0 AND ("RetiredAt" IS NULL OR "ApprovedAt" IS NOT NULL)
                AND (NOT "AllowsUndatedLots" OR "Category" <> 'Medicine')
                AND ("SealedContainerUnits" IS NULL OR ("WholeContainerOnly" AND "SealedContainerUnits" BETWEEN 1 AND 1000000000))
                AND ("SupplyPackUnits" IS NULL OR "SupplyPackUnits" BETWEEN 1 AND 1000000000)
                AND ("SealedContainerUnits" IS NULL OR "SupplyPackUnits" IS NULL OR "SupplyPackUnits" % NULLIF("SealedContainerUnits", 0) = 0)
                """);
        });

        builder.HasKey(item => item.Id);
        builder.Property(item => item.Version).HasDefaultValue(1);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Sku).HasMaxLength(40);
        builder.Property(item => item.Name).HasMaxLength(160);
        builder.Property(item => item.Category).HasMaxLength(20);
        builder.Property(item => item.BaseUnit).HasMaxLength(30);
        builder.Property(item => item.Manufacturer).HasMaxLength(160);
        builder.Property(item => item.RegistrationReference).HasMaxLength(100);
        builder.Property(item => item.Source).HasMaxLength(160);
        builder.Property(item => item.SourceVersion).HasMaxLength(80);
        builder.Property(item => item.PermittedUse).HasMaxLength(240);
        builder.Property(item => item.ApprovedBy).HasMaxLength(100);
        builder.Property(item => item.ApprovalEvidence).HasMaxLength(240);
        builder.HasIndex(item => new { item.TenantId, item.Sku }).IsUnique();
        builder.HasOne<CatalogFormulation>().WithMany().HasForeignKey(item => new { item.TenantId, item.FormulationId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
