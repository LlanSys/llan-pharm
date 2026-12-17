using LP.Domain.Features.Accounting.Ledger.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class PeriodEventConfiguration : IEntityTypeConfiguration<PeriodEvent>
{
    public void Configure(EntityTypeBuilder<PeriodEvent> builder)
    {
        builder.ToTable("PeriodEvent", "accounting", table => table.HasCheckConstraint("CK_PeriodEvent_Reason",
            @"""Reason"" IS NOT NULL OR (""Exceptions"" IS NULL AND ""Kind"" <> 'Reopened')"));
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Kind).HasMaxLength(20);
        builder.Property(item => item.Reason).HasMaxLength(PeriodEvent.ReasonLength);
        builder.HasIndex(item => new { item.TenantId, item.PeriodId, item.OccurredAt });
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FiscalPeriod>().WithMany().HasForeignKey(item => new { item.TenantId, item.PeriodId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
