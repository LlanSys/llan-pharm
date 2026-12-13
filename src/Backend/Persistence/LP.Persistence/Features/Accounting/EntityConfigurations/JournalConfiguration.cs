using LP.Domain.Features.Accounting.Ledger.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class JournalConfiguration : IEntityTypeConfiguration<Journal>
{
    public void Configure(EntityTypeBuilder<Journal> builder)
    {
        builder.ToTable("Journal", "accounting", table =>
        {
            table.HasCheckConstraint("CK_Journal_Posted",
                @"(""Status"" = 'Posted') = (""Number"" IS NOT NULL AND ""PeriodId"" IS NOT NULL AND ""PostingDate"" IS NOT NULL AND ""PostedAt"" IS NOT NULL AND ""PostedBy"" IS NOT NULL)");
            table.HasCheckConstraint("CK_Journal_MakerChecker",
                @"""SourceKind"" NOT IN ('Manual', 'Opening') OR ""PostedBy"" IS NULL OR ""PostedBy"" <> ""CreatedBy""");
        });
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.SourceKind).HasMaxLength(60).IsRequired();
        builder.Property(item => item.SourceKey).HasMaxLength(200);
        builder.Property(item => item.Status).HasMaxLength(20);
        builder.Property(item => item.Narration).HasMaxLength(500).IsRequired();
        builder.Property(item => item.PostedBy).HasMaxLength(100);
        builder.Property(item => item.DiscardedBy).HasMaxLength(100);
        builder.Ignore(item => item.TotalDebit);
        builder.Ignore(item => item.TotalCredit);
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.SourceKind, item.SourceKey }).IsUnique().HasFilter("\"SourceKey\" IS NOT NULL");
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.Number }).IsUnique().HasFilter("\"Number\" IS NOT NULL");
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.Status, item.PostingDate });
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FiscalPeriod>().WithMany().HasForeignKey(item => new { item.TenantId, item.PeriodId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(item => item.Lines).WithOne().HasForeignKey(item => new { item.TenantId, item.JournalId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(item => item.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
    }
}
