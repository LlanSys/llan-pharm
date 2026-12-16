using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Receivables.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class CustomerReceiptConfiguration : IEntityTypeConfiguration<CustomerReceipt>
{
    public void Configure(EntityTypeBuilder<CustomerReceipt> builder)
    {
        builder.ToTable("CustomerReceipt", "accounting", table =>
        {
            table.HasCheckConstraint("CK_CustomerReceipt_Amount", @"""Amount"" > 0");
            table.HasCheckConstraint("CK_CustomerReceipt_Refund", @"(""Kind"" = 'Refund') = (""RefundOfId"" IS NOT NULL)");
            table.HasCheckConstraint("CK_CustomerReceipt_MakerChecker", @"""PostedBy"" IS NULL OR ""PostedBy"" <> ""CreatedBy""");
            table.HasCheckConstraint("CK_CustomerReceipt_Posted",
                @"(""Status"" = 'Posted') = (""JournalId"" IS NOT NULL AND ""PostedAt"" IS NOT NULL AND ""PostedBy"" IS NOT NULL)");
        });

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Kind).HasMaxLength(20);
        builder.Property(item => item.Reference).HasMaxLength(60).IsRequired();
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.Property(item => item.Status).HasMaxLength(20);
        builder.Property(item => item.PostedBy).HasMaxLength(100);
        builder.Property(item => item.DiscardedBy).HasMaxLength(100);
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.Status });
        builder.HasIndex(item => new { item.TenantId, item.CustomerId, item.ReceiptDate });
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Customer>().WithMany().HasForeignKey(item => new { item.TenantId, item.CustomerId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.MoneyAccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.CreditAccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CustomerReceipt>().WithMany().HasForeignKey(item => new { item.TenantId, item.RefundOfId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Journal>().WithMany().HasForeignKey(item => new { item.TenantId, item.JournalId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
