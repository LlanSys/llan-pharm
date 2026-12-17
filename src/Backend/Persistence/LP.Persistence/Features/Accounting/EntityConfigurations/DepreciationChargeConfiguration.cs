using LP.Domain.Features.Accounting.Assets.Entities;
using LP.Domain.Features.Accounting.Ledger.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class DepreciationChargeConfiguration : IEntityTypeConfiguration<DepreciationCharge>
{
    public void Configure(EntityTypeBuilder<DepreciationCharge> builder)
    {
        builder.ToTable("DepreciationCharge", "accounting", table =>
        {
            table.HasCheckConstraint("CK_DepreciationCharge_Amount", @"""Amount"" > 0");
        });

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.HasIndex(item => new { item.TenantId, item.RunId, item.AssetId }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.AssetId, item.Month });
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DepreciationRun>().WithMany().HasForeignKey(item => new { item.TenantId, item.RunId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FixedAsset>().WithMany().HasForeignKey(item => new { item.TenantId, item.AssetId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
