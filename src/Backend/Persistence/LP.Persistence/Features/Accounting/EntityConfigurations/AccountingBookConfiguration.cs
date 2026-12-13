using LP.Domain.Features.Accounting.Ledger.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class AccountingBookConfiguration : IEntityTypeConfiguration<AccountingBook>
{
    public void Configure(EntityTypeBuilder<AccountingBook> builder)
    {
        builder.ToTable("Book", "accounting", table => table.HasCheckConstraint("CK_Book_JournalNumber", @"""LastJournalNumber"" >= 0"));
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Code).HasMaxLength(20).IsRequired();
        builder.Property(item => item.Name).HasMaxLength(160).IsRequired();
        builder.Property(item => item.Currency).HasMaxLength(3).IsRequired();
        builder.HasIndex(item => new { item.TenantId, item.LegalOwnerId }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.Code }).IsUnique();
    }
}
