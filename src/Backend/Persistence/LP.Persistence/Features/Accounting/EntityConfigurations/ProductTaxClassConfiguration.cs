using LP.Domain.Features.Accounting.Tax.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class ProductTaxClassConfiguration : IEntityTypeConfiguration<ProductTaxClass>
{
    public void Configure(EntityTypeBuilder<ProductTaxClass> builder)
    {
        builder.ToTable("ProductTaxClass", "accounting");
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Product).HasMaxLength(300).IsRequired();
        builder.Property(item => item.ItemClassCode).HasMaxLength(20);
        builder.Property(item => item.ItemTypeCode).HasMaxLength(4);
        builder.Property(item => item.PackagingUnitCode).HasMaxLength(10);
        builder.Property(item => item.QuantityUnitCode).HasMaxLength(10);
        builder.Property(item => item.OriginCountryCode).HasMaxLength(2);
        builder.Ignore(item => item.Item);
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.ProductId, item.EffectiveFrom }).IsUnique();
        builder.HasOne<TaxCode>().WithMany().HasForeignKey(item => new { item.TenantId, item.TaxCodeId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
