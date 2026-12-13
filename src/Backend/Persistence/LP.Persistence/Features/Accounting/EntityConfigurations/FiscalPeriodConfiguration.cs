using LP.Domain.Features.Accounting.Ledger.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class FiscalPeriodConfiguration : IEntityTypeConfiguration<FiscalPeriod>
{
    public void Configure(EntityTypeBuilder<FiscalPeriod> builder)
    {
        builder.ToTable("FiscalPeriod", "accounting", table => table.HasCheckConstraint("CK_FiscalPeriod_Range",
            @"""Number"" BETWEEN 1 AND 13 AND ""StartDate"" <= ""EndDate"""));
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Status).HasMaxLength(20);
        builder.Property(item => item.ClosedBy).HasMaxLength(100);
        builder.Property(item => item.ReopenedBy).HasMaxLength(100);
        builder.Property(item => item.ReopenReason).HasMaxLength(240);
        builder.Ignore(item => item.IsAdjustment);
        builder.Ignore(item => item.IsOpen);
        builder.HasIndex(item => new { item.TenantId, item.FiscalYearId, item.Number }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.StartDate });
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FiscalYear>().WithMany().HasForeignKey(item => new { item.TenantId, item.FiscalYearId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
