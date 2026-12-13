using LP.Domain.Features.Accounting.Stock.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class StockFeedCursorConfiguration : IEntityTypeConfiguration<StockFeedCursor>
{
    public void Configure(EntityTypeBuilder<StockFeedCursor> builder)
    {
        builder.ToTable("StockFeedCursor", "accounting");
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.HasIndex(item => item.TenantId).IsUnique();
    }
}
