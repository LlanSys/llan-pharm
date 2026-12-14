using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Tax.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class VatAdjustmentConfiguration : IEntityTypeConfiguration<VatAdjustment>
{
    public void Configure(EntityTypeBuilder<VatAdjustment> builder)
    {
        builder.ToTable("VatAdjustment", "accounting", table =>
        {
            table.HasCheckConstraint("CK_VatAdjustment_Amount", @"""Amount"" > 0");
            table.HasCheckConstraint("CK_VatAdjustment_MakerChecker", @"""PostedBy"" IS NULL OR ""PostedBy"" <> ""CreatedBy""");
            table.HasCheckConstraint("CK_VatAdjustment_Posted",
                @"(""Status"" = 'Posted') = (""JournalId"" IS NOT NULL AND ""PostedAt"" IS NOT NULL AND ""PostedBy"" IS NOT NULL)");
        });
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Side).HasMaxLength(20);
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.Property(item => item.Reason).HasMaxLength(500).IsRequired();
        builder.Property(item => item.Status).HasMaxLength(20);
        builder.Property(item => item.PostedBy).HasMaxLength(100);
        builder.Property(item => item.DiscardedBy).HasMaxLength(100);
        builder.Ignore(item => item.SignedAmount);
        builder.Ignore(item => item.VatLine);
        builder.Ignore(item => item.CounterLine);
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.Status });
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.CounterAccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Journal>().WithMany().HasForeignKey(item => new { item.TenantId, item.JournalId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
