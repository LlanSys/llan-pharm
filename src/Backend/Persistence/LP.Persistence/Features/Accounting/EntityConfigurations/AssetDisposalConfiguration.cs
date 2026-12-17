using LP.Domain.Features.Accounting.Assets.Entities;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Tax.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class AssetDisposalConfiguration : IEntityTypeConfiguration<AssetDisposal>
{
    public void Configure(EntityTypeBuilder<AssetDisposal> builder)
    {
        builder.ToTable("AssetDisposal", "accounting", table =>
        {
            table.HasCheckConstraint("CK_AssetDisposal_Proceeds", @"(""Kind"" = 'Sale') = (""Proceeds"" > 0 AND ""MoneyAccountId"" IS NOT NULL) AND ""Proceeds"" >= 0 AND ""TaxAmount"" >= 0");
            table.HasCheckConstraint("CK_AssetDisposal_MakerChecker", @"""PostedBy"" IS NULL OR ""PostedBy"" <> ""CreatedBy""");
            table.HasCheckConstraint("CK_AssetDisposal_Posted", @"(""Status"" = 'Posted') = (""PostedAt"" IS NOT NULL AND ""PostedBy"" IS NOT NULL)");
            table.HasCheckConstraint("CK_AssetDisposal_Journal", @"(""Status"" = 'Posted' OR ""JournalId"" IS NULL) AND (""Status"" <> 'Posted' OR ""Kind"" = 'Correction' OR ""JournalId"" IS NOT NULL)");
        });

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Kind).HasMaxLength(20);
        builder.Property(item => item.Reason).HasMaxLength(500).IsRequired();
        builder.Property(item => item.Reference).HasMaxLength(100);
        builder.Property(item => item.Proceeds).HasPrecision(18, 2);
        builder.Property(item => item.TaxAmount).HasPrecision(18, 2);
        builder.Property(item => item.DepreciationAdjustment).HasPrecision(18, 2);
        builder.Property(item => item.CarryingAmount).HasPrecision(18, 2);
        builder.Property(item => item.GainOrLoss).HasPrecision(18, 2);
        builder.Property(item => item.Status).HasMaxLength(20);
        builder.Property(item => item.PostedBy).HasMaxLength(100);
        builder.Property(item => item.DiscardedBy).HasMaxLength(100);
        builder.HasIndex(item => new { item.TenantId, item.AssetId }).IsUnique().HasFilter(@"""Status"" <> 'Discarded'");
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.Status });
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FixedAsset>().WithMany().HasForeignKey(item => new { item.TenantId, item.AssetId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.MoneyAccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TaxCode>().WithMany().HasForeignKey(item => new { item.TenantId, item.TaxCodeId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Journal>().WithMany().HasForeignKey(item => new { item.TenantId, item.JournalId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
