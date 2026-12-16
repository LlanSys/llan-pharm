using System.Text.Json;
using LP.Domain.Features.Accounting.Cash;
using LP.Domain.Features.Accounting.Cash.Entities;
using LP.Domain.Features.Accounting.Ledger.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class CashAccountConfiguration : IEntityTypeConfiguration<CashAccount>
{
    public void Configure(EntityTypeBuilder<CashAccount> builder)
    {
        builder.ToTable("CashAccount", "accounting", table =>
            table.HasCheckConstraint("CK_CashAccount_Layout", @"""Kind"" <> 'Cash' OR ""Layout"" IS NULL"));

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Kind).HasMaxLength(20);
        builder.Property(item => item.Name).HasMaxLength(120).IsRequired();
        builder.Property(item => item.AccountNumber).HasMaxLength(40);
        builder.Property(item => item.Layout).HasMaxLength(2000).HasConversion(
            layout => JsonSerializer.Serialize(layout, JsonSerializerOptions.Default),
            text => JsonSerializer.Deserialize<StatementLayout>(text, JsonSerializerOptions.Default));

        builder.HasIndex(item => new { item.TenantId, item.BookId });
        // One registration per ledger account and branch, and one when the ledger account has no branch.
        builder.HasIndex(item => new { item.TenantId, item.AccountId, item.BranchId }).IsUnique().AreNullsDistinct(false);
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.AccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
