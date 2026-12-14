using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Tax.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class TaxCodeConfiguration : IEntityTypeConfiguration<TaxCode>
{
    public void Configure(EntityTypeBuilder<TaxCode> builder)
    {
        builder.ToTable("TaxCode", "accounting", table => table.HasCheckConstraint("CK_TaxCode_KraConfirmed",
            @"""KraConfirmedAt"" IS NULL OR (""KraTaxType"" IS NOT NULL AND ""KraConfirmedBy"" IS NOT NULL)"));
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Code).HasMaxLength(20).IsRequired();
        builder.Property(item => item.Name).HasMaxLength(160).IsRequired();
        builder.Property(item => item.Treatment).HasMaxLength(20);
        builder.Property(item => item.KraTaxType).HasMaxLength(4);
        builder.Property(item => item.KraConfirmedBy).HasMaxLength(100);
        builder.Ignore(item => item.IsKraConfirmed);
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.Code }).IsUnique();
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
