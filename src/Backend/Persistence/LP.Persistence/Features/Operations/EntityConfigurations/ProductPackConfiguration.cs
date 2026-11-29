using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;
internal sealed class ProductPackConfiguration : IEntityTypeConfiguration<ProductPack>
{
    public void Configure(EntityTypeBuilder<ProductPack> builder)
    {
        builder.ToTable("ProductPack", "operations", table => table.HasCheckConstraint("CK_ProductPack_Invariant", @"""UnitsPerPack"" > 0"));
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Name).HasMaxLength(100);
        builder.Property(item => item.BaseUnit).HasMaxLength(30);
        builder.Property(item => item.Barcode).HasMaxLength(80);
        builder.HasIndex(item => new { item.TenantId, item.Barcode }).IsUnique();
        builder.HasOne<CatalogProduct>().WithMany().HasForeignKey(item => new { item.TenantId, item.ProductId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
