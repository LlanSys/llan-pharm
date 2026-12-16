using LP.Domain.Features.Accounting.Cash.Entities;
using LP.Domain.Features.Accounting.Ledger.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class BankMatchItemConfiguration : IEntityTypeConfiguration<BankMatchItem>
{
    public void Configure(EntityTypeBuilder<BankMatchItem> builder)
    {
        builder.ToTable("BankMatchItem", "accounting", table =>
            table.HasCheckConstraint("CK_BankMatchItem_Side", @"(""StatementLineId"" IS NULL) <> (""JournalLineId"" IS NULL)"));

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        // A line is in one live match at a time; undoing a match frees its lines.
        builder.HasIndex(item => new { item.TenantId, item.StatementLineId }).IsUnique().HasFilter(@"NOT ""IsReleased"" AND ""StatementLineId"" IS NOT NULL");
        builder.HasIndex(item => new { item.TenantId, item.JournalLineId }).IsUnique().HasFilter(@"NOT ""IsReleased"" AND ""JournalLineId"" IS NOT NULL");
        builder.HasOne<BankStatementLine>().WithMany().HasForeignKey(item => new { item.TenantId, item.StatementLineId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<JournalLine>().WithMany().HasForeignKey(item => new { item.TenantId, item.JournalLineId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
