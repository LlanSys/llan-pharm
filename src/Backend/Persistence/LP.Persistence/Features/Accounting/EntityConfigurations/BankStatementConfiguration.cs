using LP.Domain.Features.Accounting.Cash.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class BankStatementConfiguration : IEntityTypeConfiguration<BankStatement>
{
    public void Configure(EntityTypeBuilder<BankStatement> builder)
    {
        builder.ToTable("BankStatement", "accounting", table =>
        {
            table.HasCheckConstraint("CK_BankStatement_Dates", @"""ToDate"" >= ""FromDate""");
            table.HasCheckConstraint("CK_BankStatement_Voided", @"""IsVoided"" = (""VoidedAt"" IS NOT NULL AND ""VoidedBy"" IS NOT NULL)");
        });

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.FileName).HasMaxLength(200).IsRequired();
        builder.Property(item => item.OpeningBalance).HasPrecision(18, 2);
        builder.Property(item => item.ClosingBalance).HasPrecision(18, 2);
        builder.Property(item => item.VoidedBy).HasMaxLength(100);
        builder.HasIndex(item => new { item.TenantId, item.CashAccountId, item.ToDate });
        builder.HasMany(item => item.Lines).WithOne().HasForeignKey(item => new { item.TenantId, item.StatementId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(item => item.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
        builder.HasOne<CashAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.CashAccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
