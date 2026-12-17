using LP.Domain.Features.Accounting.Assets.Entities;
using LP.Domain.Features.Accounting.Ledger.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class FixedAssetConfiguration : IEntityTypeConfiguration<FixedAsset>
{
    public void Configure(EntityTypeBuilder<FixedAsset> builder)
    {
        builder.ToTable("FixedAsset", "accounting", table =>
        {
            table.HasCheckConstraint("CK_FixedAsset_Amounts", @"""Cost"" > 0 AND ""ResidualValue"" >= 0 AND ""ResidualValue"" <= ""Cost"" AND ""UsefulLifeMonths"" BETWEEN 1 AND 600");
            table.HasCheckConstraint("CK_FixedAsset_Depreciation", @"""OpeningDepreciation"" >= 0 AND ""AccumulatedDepreciation"" >= ""OpeningDepreciation"" AND ""AccumulatedDepreciation"" <= ""Cost"" - ""ResidualValue""");
            table.HasCheckConstraint("CK_FixedAsset_Opening", @"""OpeningThrough"" IS NOT NULL OR ""OpeningDepreciation"" = 0");
            table.HasCheckConstraint("CK_FixedAsset_Dates", @"""InServiceDate"" >= ""AcquisitionDate""");
            table.HasCheckConstraint("CK_FixedAsset_MakerChecker", @"""ApprovedBy"" IS NULL OR ""ApprovedBy"" <> ""CreatedBy""");
            table.HasCheckConstraint("CK_FixedAsset_Approved", @"(""Status"" IN ('Active', 'Disposed', 'Removed')) = (""ApprovedAt"" IS NOT NULL AND ""ApprovedBy"" IS NOT NULL)");
            table.HasCheckConstraint("CK_FixedAsset_Left", @"(""Status"" IN ('Disposed', 'Removed')) = (""DisposalDate"" IS NOT NULL)");
        });

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Code).HasMaxLength(30).IsRequired();
        builder.Property(item => item.Name).HasMaxLength(200).IsRequired();
        builder.Property(item => item.SerialNumber).HasMaxLength(100);
        builder.Property(item => item.Reference).HasMaxLength(100);
        builder.Property(item => item.Cost).HasPrecision(18, 2);
        builder.Property(item => item.ResidualValue).HasPrecision(18, 2);
        builder.Property(item => item.OpeningDepreciation).HasPrecision(18, 2);
        builder.Property(item => item.AccumulatedDepreciation).HasPrecision(18, 2);
        builder.Property(item => item.Status).HasMaxLength(20);
        builder.Property(item => item.ApprovedBy).HasMaxLength(100);
        builder.Property(item => item.DiscardedBy).HasMaxLength(100);
        builder.Ignore(item => item.CarryingAmount);
        builder.Ignore(item => item.FirstMonth);
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.Code }).IsUnique().HasFilter(@"""Status"" NOT IN ('Discarded', 'Removed')");
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.Status });
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AssetCategory>().WithMany().HasForeignKey(item => new { item.TenantId, item.CategoryId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.AssetAccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
