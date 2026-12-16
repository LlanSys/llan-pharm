using LP.Domain.Features.Accounting.Cash.Entities;
using LP.Domain.Features.Accounting.Ledger.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class CashTransactionConfiguration : IEntityTypeConfiguration<CashTransaction>
{
    public void Configure(EntityTypeBuilder<CashTransaction> builder)
    {
        builder.ToTable("CashTransaction", "accounting", table =>
        {
            table.HasCheckConstraint("CK_CashTransaction_Amount", @"""Amount"" > 0");
            table.HasCheckConstraint("CK_CashTransaction_Sides",
                @"(""Kind"" = 'Transfer') = (""ToCashAccountId"" IS NOT NULL) AND (""Kind"" = 'Transfer') = (""CounterAccountId"" IS NULL) "
                + @"AND (""ToCashAccountId"" IS NULL OR ""ToCashAccountId"" <> ""CashAccountId"")");

            table.HasCheckConstraint("CK_CashTransaction_MakerChecker", @"""PostedBy"" IS NULL OR ""PostedBy"" <> ""CreatedBy""");
            table.HasCheckConstraint("CK_CashTransaction_Posted",
                @"(""Status"" = 'Posted') = (""JournalId"" IS NOT NULL AND ""PostedAt"" IS NOT NULL AND ""PostedBy"" IS NOT NULL)");
        });

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Kind).HasMaxLength(20);
        builder.Property(item => item.Reference).HasMaxLength(60).IsRequired();
        builder.Property(item => item.Narration).HasMaxLength(300).IsRequired();
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.Property(item => item.Status).HasMaxLength(20);
        builder.Property(item => item.PostedBy).HasMaxLength(100);
        builder.Property(item => item.DiscardedBy).HasMaxLength(100);
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.TransactionDate });
        // A statement line is explained once; a discarded draft frees it.
        builder.HasIndex(item => new { item.TenantId, item.StatementLineId }).IsUnique()
            .HasFilter(@"""StatementLineId"" IS NOT NULL AND ""Status"" <> 'Discarded'");

        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CashAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.CashAccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CashAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.ToCashAccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.CounterAccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<BankStatementLine>().WithMany().HasForeignKey(item => new { item.TenantId, item.StatementLineId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Journal>().WithMany().HasForeignKey(item => new { item.TenantId, item.JournalId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
