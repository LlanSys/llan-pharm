using LP.Domain.Features.Accounting.Cash;
using LP.Domain.Features.Accounting.Cash.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class BankStatementLineConfiguration : IEntityTypeConfiguration<BankStatementLine>
{
    public void Configure(EntityTypeBuilder<BankStatementLine> builder)
    {
        builder.ToTable("BankStatementLine", "accounting", table =>
            table.HasCheckConstraint("CK_BankStatementLine_Amount", @"""Amount"" <> 0"));

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Description).HasMaxLength(StatementFile.MaxDescription).IsRequired();
        builder.Property(item => item.Reference).HasMaxLength(StatementFile.MaxReference);
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.Property(item => item.Fingerprint).HasMaxLength(64).IsRequired();
        builder.HasIndex(item => new { item.TenantId, item.CashAccountId, item.Date });
        builder.HasIndex(item => new { item.TenantId, item.CashAccountId, item.Fingerprint }).IsUnique().HasFilter(@"NOT ""IsVoided""");
        builder.HasIndex(item => new { item.TenantId, item.StatementId, item.LineNumber }).IsUnique();
        builder.HasOne<CashAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.CashAccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
