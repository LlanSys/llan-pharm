using LP.Domain.Features.Accounting.Ledger.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class JournalLineConfiguration : IEntityTypeConfiguration<JournalLine>
{
    public void Configure(EntityTypeBuilder<JournalLine> builder)
    {
        builder.ToTable("JournalLine", "accounting", table =>
        {
            table.HasCheckConstraint("CK_JournalLine_OneSided", @"(""Debit"" > 0 AND ""Credit"" = 0) OR (""Credit"" > 0 AND ""Debit"" = 0)");

            // A tax snapshot is whole or absent, and its amounts are never negative.
            table.HasCheckConstraint("CK_JournalLine_TaxSnapshot",
                @"(""TaxCodeId"" IS NULL AND ""TaxCode"" IS NULL AND ""TaxDirection"" IS NULL AND ""TaxRatePercent"" IS NULL AND ""TaxRounding"" IS NULL "
                + @"AND ""TaxableAmount"" IS NULL AND ""TaxAmount"" IS NULL AND ""TaxRecoverable"" IS NULL AND ""TaxProductId"" IS NULL) "
                + @"OR (""TaxCodeId"" IS NOT NULL AND ""TaxCode"" IS NOT NULL AND ""TaxDirection"" IS NOT NULL AND ""TaxRatePercent"" IS NOT NULL "
                + @"AND ""TaxRounding"" IS NOT NULL AND ""TaxableAmount"" >= 0 AND ""TaxAmount"" >= 0 AND ""TaxRecoverable"" IS NOT NULL)");

            table.HasCheckConstraint("CK_JournalLine_TaxInclusive", @"NOT ""TaxInclusive"" OR ""TaxCodeId"" IS NOT NULL");
        });
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Debit).HasPrecision(18, 2);
        builder.Property(item => item.Credit).HasPrecision(18, 2);
        builder.Property(item => item.Narration).HasMaxLength(240);
        builder.Ignore(item => item.IsOneSided);
        builder.Ignore(item => item.Tax);
        builder.Property(item => item.TaxCode).HasMaxLength(20);
        builder.Property(item => item.TaxDirection).HasConversion<string>().HasMaxLength(20);
        builder.Property(item => item.TaxRatePercent).HasPrecision(7, 4);
        builder.Property(item => item.TaxRounding).HasConversion<string>().HasMaxLength(20);
        builder.Property(item => item.TaxableAmount).HasPrecision(18, 2);
        builder.Property(item => item.TaxAmount).HasPrecision(18, 2);
        builder.Property(item => item.TaxInclusive).HasDefaultValue(false);
        builder.HasIndex(item => new { item.TenantId, item.TaxCodeId }).HasFilter("\"TaxCodeId\" IS NOT NULL");
        builder.HasIndex(item => new { item.TenantId, item.JournalId, item.LineNumber }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.AccountId });
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.AccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
