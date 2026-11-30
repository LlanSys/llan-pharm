using LP.Domain.Features.Operations.StockJournal.Entities;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.Domain.Features.Operations.Enrollment.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class StockAuthorityWindowConfiguration : IEntityTypeConfiguration<StockAuthorityWindow>
{
    public void Configure(EntityTypeBuilder<StockAuthorityWindow> builder)
    {
        builder.ToTable("StockAuthorityWindow", "operations", table =>
        {
            table.HasCheckConstraint("CK_StockAuthorityWindow_Lifetime",
                "\"ExpiresAt\" > \"StartsAt\" AND \"ExpiresAt\" <= \"StartsAt\" + INTERVAL '12 hours'");

            table.HasCheckConstraint("CK_StockAuthorityWindow_ReturnClosure", "\"BudgetReturnId\" IS NULL OR \"ClosedAt\" IS NOT NULL");
        });

        builder.HasOne<StockBudgetReturn>().WithMany().HasForeignKey(x => new { x.TenantId, x.Id, x.BudgetReturnId })
            .HasPrincipalKey(x => new { x.TenantId, x.WindowId, x.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.Purpose).HasMaxLength(40).HasDefaultValue("stock-budget-only");
        builder.Property(x => x.JournalHash).HasMaxLength(64).HasDefaultValue(new string('0', 64));
        builder.Property(x => x.JournalSequence).HasDefaultValue(0L);
        builder.ToTable("StockAuthorityWindow", "operations", t => t.HasCheckConstraint("CK_StockAuthorityWindow_Journal",
            "\"Purpose\" IN ('stock-budget-only','inventory-consumption') AND \"JournalSequence\" BETWEEN 0 AND 10000 AND \"JournalHash\" ~ '^[0-9A-F]{64}$' AND (\"SettlementId\" IS NULL OR (\"ClosedAt\" IS NOT NULL AND \"Purpose\" = 'inventory-consumption' AND \"BudgetReturnId\" IS NULL))"));

        builder.HasOne<StockWindowSettlement>().WithMany().HasForeignKey(x => new { x.TenantId, x.Id, x.SettlementId })
            .HasPrincipalKey(x => new { x.TenantId, x.WindowId, x.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.TenantId, x.Id });
        builder.HasIndex(x => new { x.TenantId, x.DeviceId }).IsUnique().HasFilter("\"ClosedAt\" IS NULL");
        builder.HasIndex(x => new { x.TenantId, x.DeviceId, x.Reference }).IsUnique();
        builder.Property(x => x.Reference).HasMaxLength(100);
        builder.Property(x => x.Canonical).HasMaxLength(4000);
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.Property(x => x.ClosedBy).HasMaxLength(100);
        builder.Property(x => x.ClosureReason).HasMaxLength(1000);
        builder.HasOne<TillRegistration>().WithMany().HasForeignKey(x => new { x.TenantId, x.DeviceId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<PharmacyBranch>().WithMany().HasForeignKey(x => new { x.TenantId, x.BranchId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
