using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Tax.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class VatSettlementConfiguration : IEntityTypeConfiguration<VatSettlement>
{
    public void Configure(EntityTypeBuilder<VatSettlement> builder)
    {
        builder.ToTable("VatSettlement", "accounting", table =>
        {
            table.HasCheckConstraint("CK_VatSettlement_MakerChecker", @"""PostedBy"" IS NULL OR ""PostedBy"" <> ""CreatedBy""");
            table.HasCheckConstraint("CK_VatSettlement_Posted",
                @"(""Status"" = 'Posted') = (""JournalId"" IS NOT NULL AND ""PostedAt"" IS NOT NULL AND ""PostedBy"" IS NOT NULL)");
        });
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.OutputBalance).HasPrecision(18, 2);
        builder.Property(item => item.InputBalance).HasPrecision(18, 2);
        builder.Property(item => item.Status).HasMaxLength(20);
        builder.Property(item => item.PostedBy).HasMaxLength(100);
        builder.Property(item => item.DiscardedBy).HasMaxLength(100);
        builder.Ignore(item => item.NetPayable);

        // One live settlement per period: a draft waiting for review or the posted one.
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.PeriodId }).IsUnique().HasFilter("\"Status\" <> 'Discarded'");
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FiscalPeriod>().WithMany().HasForeignKey(item => new { item.TenantId, item.PeriodId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Journal>().WithMany().HasForeignKey(item => new { item.TenantId, item.JournalId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
