using LP.Domain.Features.Accounting.Stock.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class StockTransitLotConfiguration : IEntityTypeConfiguration<StockTransitLot>
{
    public void Configure(EntityTypeBuilder<StockTransitLot> builder)
    {
        builder.ToTable("StockTransitLot", "accounting", table =>
            table.HasCheckConstraint("CK_StockTransitLot_NotNegative", @"""Quantity"" >= 0 AND ""Value"" >= 0 AND (""Quantity"" > 0 OR ""Value"" = 0)"));
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Value).HasPrecision(18, 2);
        builder.HasIndex(item => new { item.TenantId, item.TransferId, item.ProductId }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.LegalOwnerId });
    }
}
