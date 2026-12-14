using LP.Domain.Features.Accounting.Stock.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class ProductValuationConfiguration : IEntityTypeConfiguration<ProductValuation>
{
    public void Configure(EntityTypeBuilder<ProductValuation> builder)
    {
        builder.ToTable("ProductValuation", "accounting", table =>
        {
            table.HasCheckConstraint("CK_ProductValuation_NotNegative", @"""Quantity"" >= 0 AND ""Value"" >= 0");
            table.HasCheckConstraint("CK_ProductValuation_EmptyHasNoValue", @"""Quantity"" > 0 OR ""Value"" = 0");
        });
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Product).HasMaxLength(300).IsRequired();
        builder.Property(item => item.BaseUnit).HasMaxLength(40).IsRequired();
        builder.Property(item => item.Value).HasPrecision(18, 2);
        builder.Property(item => item.AverageCost).HasPrecision(18, 6);
        builder.Ignore(item => item.State);
        builder.HasIndex(item => new { item.TenantId, item.LegalOwnerId, item.ProductId }).IsUnique();
    }
}
