using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Receivables.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customer", "accounting", table =>
        {
            table.HasCheckConstraint("CK_Customer_Terms", @"""PaymentTermsDays"" BETWEEN 0 AND 365");
            table.HasCheckConstraint("CK_Customer_CreditLimit", @"""CreditLimit"" IS NULL OR ""CreditLimit"" >= 0");
        });

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Code).HasMaxLength(20).IsRequired();
        builder.Property(item => item.Kind).HasMaxLength(20);
        builder.Property(item => item.Name).HasMaxLength(160).IsRequired();
        builder.Property(item => item.KraPin).HasMaxLength(11);
        builder.Property(item => item.CreditLimit).HasPrecision(18, 2);
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.Code }).IsUnique();
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.ReceivablesAccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
