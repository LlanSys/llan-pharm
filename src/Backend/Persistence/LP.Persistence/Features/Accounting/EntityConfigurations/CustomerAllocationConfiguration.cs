using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Receivables.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class CustomerAllocationConfiguration : IEntityTypeConfiguration<CustomerAllocation>
{
    public void Configure(EntityTypeBuilder<CustomerAllocation> builder)
    {
        builder.ToTable("CustomerAllocation", "accounting", table =>
            table.HasCheckConstraint("CK_CustomerAllocation_Amount", @"""Amount"" > 0"));

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Source).HasMaxLength(20);
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.HasIndex(item => new { item.TenantId, item.InvoiceId });
        builder.HasIndex(item => new { item.TenantId, item.SourceId });
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.CustomerId });
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Customer>().WithMany().HasForeignKey(item => new { item.TenantId, item.CustomerId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CustomerDocument>().WithMany().HasForeignKey(item => new { item.TenantId, item.InvoiceId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Journal>().WithMany().HasForeignKey(item => new { item.TenantId, item.JournalId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
