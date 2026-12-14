using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Stock.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class StockPostingItemConfiguration : IEntityTypeConfiguration<StockPostingItem>
{
    public void Configure(EntityTypeBuilder<StockPostingItem> builder)
    {
        builder.ToTable("StockPosting", "accounting", table =>
        {
            table.HasCheckConstraint("CK_StockPosting_Complete",
                @"(""Status"" IN ('Posted', 'Ignored')) = (""ValuationApplied"" AND ""CompletedAt"" IS NOT NULL AND ""Value"" IS NOT NULL)");
            table.HasCheckConstraint("CK_StockPosting_Journal", @"""JournalId"" IS NULL OR ""Status"" = 'Posted'");
        });
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.SourceKind).HasMaxLength(60).IsRequired();
        builder.Property(item => item.SourceKey).HasMaxLength(200).IsRequired();
        builder.Property(item => item.Reference).HasMaxLength(100).IsRequired();
        builder.Property(item => item.ReasonCode).HasMaxLength(20);
        builder.Property(item => item.Status).HasMaxLength(20);
        builder.Property(item => item.StatusReason).HasMaxLength(StockPostingItem.ReasonLength);
        builder.Property(item => item.Value).HasPrecision(18, 2);
        builder.Ignore(item => item.IsOpen);
        builder.HasIndex(item => new { item.TenantId, item.SourceKind, item.SourceKey }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.Status, item.RecordedAt });
        builder.HasIndex(item => new { item.TenantId, item.LegalOwnerId, item.TransferId });
        builder.HasOne<Journal>().WithMany().HasForeignKey(item => new { item.TenantId, item.JournalId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(item => item.Lines).WithOne().HasForeignKey(item => new { item.TenantId, item.ItemId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(item => item.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
    }
}
