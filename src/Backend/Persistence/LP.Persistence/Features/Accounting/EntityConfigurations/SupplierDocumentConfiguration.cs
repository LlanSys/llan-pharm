using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Payables.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class SupplierDocumentConfiguration : IEntityTypeConfiguration<SupplierDocument>
{
    public void Configure(EntityTypeBuilder<SupplierDocument> builder)
    {
        builder.ToTable("SupplierDocument", "accounting", table =>
        {
            table.HasCheckConstraint("CK_SupplierDocument_Amounts",
                @"""NetAmount"" >= 0 AND ""TaxAmount"" >= 0 AND ""RecoverableTax"" >= 0 AND ""RecoverableTax"" <= ""TaxAmount"" "
                + @"AND ""Total"" = ""NetAmount"" + ""TaxAmount""");
            table.HasCheckConstraint("CK_SupplierDocument_Original",
                @"(""Kind"" = 'CreditNote') = (""OriginalDocumentId"" IS NOT NULL)");
            table.HasCheckConstraint("CK_SupplierDocument_Due", @"""DueDate"" >= ""DocumentDate""");
            table.HasCheckConstraint("CK_SupplierDocument_MakerChecker", @"""PostedBy"" IS NULL OR ""PostedBy"" <> ""CreatedBy""");
            table.HasCheckConstraint("CK_SupplierDocument_Posted",
                @"(""Status"" = 'Posted') = (""JournalId"" IS NOT NULL AND ""PostedAt"" IS NOT NULL AND ""PostedBy"" IS NOT NULL)");
        });
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Kind).HasMaxLength(20);
        builder.Property(item => item.SupplierReference).HasMaxLength(60).IsRequired();
        builder.Property(item => item.EtimsInvoiceNumber).HasMaxLength(60);
        builder.Property(item => item.Narration).HasMaxLength(500).IsRequired();
        builder.Property(item => item.NetAmount).HasPrecision(18, 2);
        builder.Property(item => item.TaxAmount).HasPrecision(18, 2);
        builder.Property(item => item.RecoverableTax).HasPrecision(18, 2);
        builder.Property(item => item.Total).HasPrecision(18, 2);
        builder.Property(item => item.Status).HasMaxLength(20);
        builder.Property(item => item.PostedBy).HasMaxLength(100);
        builder.Property(item => item.DiscardedBy).HasMaxLength(100);
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.Status });
        builder.HasIndex(item => new { item.TenantId, item.SupplierId, item.DocumentDate });
        // A supplier's document number is used once per kind; a discarded draft frees it.
        builder.HasIndex(item => new { item.TenantId, item.SupplierId, item.Kind, item.SupplierReference }).IsUnique()
            .HasFilter(@"""Status"" <> 'Discarded'");
        builder.HasMany(item => item.Lines).WithOne().HasForeignKey(item => new { item.TenantId, item.DocumentId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(item => item.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Supplier>().WithMany().HasForeignKey(item => new { item.TenantId, item.SupplierId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SupplierDocument>().WithMany().HasForeignKey(item => new { item.TenantId, item.OriginalDocumentId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Journal>().WithMany().HasForeignKey(item => new { item.TenantId, item.JournalId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
