using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Receivables.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class CustomerDocumentConfiguration : IEntityTypeConfiguration<CustomerDocument>
{
    public void Configure(EntityTypeBuilder<CustomerDocument> builder)
    {
        builder.ToTable("CustomerDocument", "accounting", table =>
        {
            table.HasCheckConstraint("CK_CustomerDocument_Total", @"""Total"" > 0");
            table.HasCheckConstraint("CK_CustomerDocument_Original", @"(""Kind"" = 'CreditNote') = (""OriginalDocumentId"" IS NOT NULL)");
            table.HasCheckConstraint("CK_CustomerDocument_Dates", @"""DueDate"" >= ""DocumentDate"" AND ""PostingDate"" >= ""DocumentDate""");
        });

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Kind).HasMaxLength(20);
        builder.Property(item => item.SaleKey).HasMaxLength(200).IsRequired();
        builder.Property(item => item.Reference).HasMaxLength(60).IsRequired();
        builder.Property(item => item.Total).HasPrecision(18, 2);
        // One sale or return issues at most one document to each customer.
        builder.HasIndex(item => new { item.TenantId, item.CustomerId, item.Kind, item.SaleKey }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.DocumentDate });
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Customer>().WithMany().HasForeignKey(item => new { item.TenantId, item.CustomerId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CustomerDocument>().WithMany().HasForeignKey(item => new { item.TenantId, item.OriginalDocumentId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Journal>().WithMany().HasForeignKey(item => new { item.TenantId, item.JournalId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
