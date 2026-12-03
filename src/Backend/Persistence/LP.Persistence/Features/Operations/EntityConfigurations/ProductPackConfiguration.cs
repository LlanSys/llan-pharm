using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;
internal sealed class ProductPackConfiguration : IEntityTypeConfiguration<ProductPack>
{
    public void Configure(EntityTypeBuilder<ProductPack> builder)
    {
        builder.ToTable("ProductPack", "operations", table =>
        {
            table.HasCheckConstraint("CK_ProductPack_Invariant", @"""UnitsPerPack"" > 0");
            table.HasCheckConstraint("CK_ProductPack_Lineage", """
                ("Version" = 1 AND "SeriesRootId" IS NULL AND "ReplacesId" IS NULL)
                OR ("Version" > 1 AND "SeriesRootId" IS NOT NULL AND "ReplacesId" IS NOT NULL AND "Barcode" IS NULL)
                """);

            table.HasCheckConstraint("CK_ProductPack_End", """
                ("EndedAt" IS NULL AND "EndedBy" IS NULL) OR ("EndedAt" IS NOT NULL AND "EndedBy" IS NOT NULL)
                """);
        });

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Name).HasMaxLength(100);
        builder.Property(item => item.BaseUnit).HasMaxLength(30);
        builder.Property(item => item.Barcode).HasMaxLength(80);
        builder.HasIndex(item => new { item.TenantId, item.Barcode }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.ReplacesId }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.SeriesRootId, item.Version }).IsUnique();
        builder.Property(item => item.Version).HasDefaultValue(1);
        builder.Property(item => item.EndedBy).HasMaxLength(100);
        builder.HasOne(item => item.SeriesRoot).WithMany()
            .HasForeignKey(item => new { item.TenantId, item.ProductId, item.SeriesRootId })
            .HasPrincipalKey(item => new { item.TenantId, item.ProductId, item.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ProductPack>().WithMany()
            .HasForeignKey(item => new { item.TenantId, item.ProductId, item.ReplacesId })
            .HasPrincipalKey(item => new { item.TenantId, item.ProductId, item.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.Product).WithMany().HasForeignKey(item => new { item.TenantId, item.ProductId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
