using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Payables.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class SupplierAllocationConfiguration : IEntityTypeConfiguration<SupplierAllocation>
{
    public void Configure(EntityTypeBuilder<SupplierAllocation> builder)
    {
        builder.ToTable("SupplierAllocation", "accounting", table =>
            table.HasCheckConstraint("CK_SupplierAllocation_Amount", @"""Amount"" > 0"));
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Source).HasMaxLength(20);
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.HasIndex(item => new { item.TenantId, item.InvoiceId });
        builder.HasIndex(item => new { item.TenantId, item.SourceId });
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.SupplierId });
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Supplier>().WithMany().HasForeignKey(item => new { item.TenantId, item.SupplierId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SupplierDocument>().WithMany().HasForeignKey(item => new { item.TenantId, item.InvoiceId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
