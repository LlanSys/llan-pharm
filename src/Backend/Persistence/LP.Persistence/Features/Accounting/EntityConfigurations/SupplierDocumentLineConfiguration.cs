using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Payables.Entities;
using LP.Domain.Features.Accounting.Tax.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class SupplierDocumentLineConfiguration : IEntityTypeConfiguration<SupplierDocumentLine>
{
    public void Configure(EntityTypeBuilder<SupplierDocumentLine> builder)
    {
        builder.ToTable("SupplierDocumentLine", "accounting", table =>
            table.HasCheckConstraint("CK_SupplierDocumentLine_Amounts", @"""NetAmount"" > 0 AND ""TaxAmount"" >= 0"));
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Description).HasMaxLength(240).IsRequired();
        builder.Property(item => item.NetAmount).HasPrecision(18, 2);
        builder.Property(item => item.TaxCode).HasMaxLength(20).IsRequired();
        builder.Property(item => item.TaxRatePercent).HasPrecision(7, 4);
        builder.Property(item => item.TaxRounding).HasConversion<string>().HasMaxLength(20);
        builder.Property(item => item.TaxAmount).HasPrecision(18, 2);
        builder.Ignore(item => item.Tax);
        builder.Ignore(item => item.Cost);
        builder.Ignore(item => item.Gross);
        builder.HasIndex(item => new { item.TenantId, item.DocumentId, item.LineNumber }).IsUnique();
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.AccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TaxCode>().WithMany().HasForeignKey(item => new { item.TenantId, item.TaxCodeId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
