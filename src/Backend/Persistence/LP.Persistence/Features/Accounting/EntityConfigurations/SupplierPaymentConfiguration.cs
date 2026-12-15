using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Payables.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class SupplierPaymentConfiguration : IEntityTypeConfiguration<SupplierPayment>
{
    public void Configure(EntityTypeBuilder<SupplierPayment> builder)
    {
        builder.ToTable("SupplierPayment", "accounting", table =>
        {
            table.HasCheckConstraint("CK_SupplierPayment_Amount", @"""Amount"" > 0");
            table.HasCheckConstraint("CK_SupplierPayment_MakerChecker", @"""PostedBy"" IS NULL OR ""PostedBy"" <> ""CreatedBy""");
            table.HasCheckConstraint("CK_SupplierPayment_Posted",
                @"(""Status"" = 'Posted') = (""JournalId"" IS NOT NULL AND ""PostedAt"" IS NOT NULL AND ""PostedBy"" IS NOT NULL)");
        });
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Reference).HasMaxLength(60).IsRequired();
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.Property(item => item.Status).HasMaxLength(20);
        builder.Property(item => item.PostedBy).HasMaxLength(100);
        builder.Property(item => item.DiscardedBy).HasMaxLength(100);
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.Status });
        builder.HasIndex(item => new { item.TenantId, item.SupplierId, item.PaymentDate });
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Supplier>().WithMany().HasForeignKey(item => new { item.TenantId, item.SupplierId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.PaymentAccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Journal>().WithMany().HasForeignKey(item => new { item.TenantId, item.JournalId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
