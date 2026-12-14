using LP.Domain.Features.Accounting.Tax.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class TaxRateConfiguration : IEntityTypeConfiguration<TaxRate>
{
    public void Configure(EntityTypeBuilder<TaxRate> builder)
    {
        builder.ToTable("TaxRate", "accounting", table => table.HasCheckConstraint("CK_TaxRate_Range",
            @"""RatePercent"" >= 0 AND ""RatePercent"" <= 100"));
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.RatePercent).HasPrecision(7, 4);
        builder.Property(item => item.Rounding).HasMaxLength(20);
        builder.HasIndex(item => new { item.TenantId, item.TaxCodeId, item.EffectiveFrom }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.BookId });
        builder.HasOne<TaxCode>().WithMany().HasForeignKey(item => new { item.TenantId, item.TaxCodeId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
