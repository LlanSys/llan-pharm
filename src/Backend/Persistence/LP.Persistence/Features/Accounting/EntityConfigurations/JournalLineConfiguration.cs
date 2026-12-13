using LP.Domain.Features.Accounting.Ledger.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class JournalLineConfiguration : IEntityTypeConfiguration<JournalLine>
{
    public void Configure(EntityTypeBuilder<JournalLine> builder)
    {
        builder.ToTable("JournalLine", "accounting", table => table.HasCheckConstraint("CK_JournalLine_OneSided",
            @"(""Debit"" > 0 AND ""Credit"" = 0) OR (""Credit"" > 0 AND ""Debit"" = 0)"));
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Debit).HasPrecision(18, 2);
        builder.Property(item => item.Credit).HasPrecision(18, 2);
        builder.Property(item => item.Narration).HasMaxLength(240);
        builder.Ignore(item => item.IsOneSided);
        builder.HasIndex(item => new { item.TenantId, item.JournalId, item.LineNumber }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.AccountId });
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.AccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
