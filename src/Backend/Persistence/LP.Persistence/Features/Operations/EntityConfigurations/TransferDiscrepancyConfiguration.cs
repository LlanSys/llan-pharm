using LP.Domain.Features.Operations.StockFoundation.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class TransferDiscrepancyConfiguration : IEntityTypeConfiguration<TransferDiscrepancy>
{
    public void Configure(EntityTypeBuilder<TransferDiscrepancy> builder)
    {
        builder.ToTable("TransferDiscrepancy", "operations", table => table.HasCheckConstraint("CK_TransferDiscrepancy_Review", """
            "Quantity" > 0 AND (
                ("ReviewedAt" IS NULL AND "ReviewedBy" IS NULL AND "ReviewEvidence" IS NULL AND "ConfirmedLoss" IS NULL)
                OR ("ReviewedAt" IS NOT NULL AND "ReviewedBy" IS NOT NULL AND "ReviewedBy" <> "CreatedBy"
                    AND "ReviewEvidence" IS NOT NULL AND "ConfirmedLoss" IS NOT NULL))
            """));

        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.TenantId, x.TransferLineId }).IsUnique().HasFilter("\"ReviewedAt\" IS NULL");
        builder.HasIndex(x => new { x.TenantId, x.TransferLineId, x.Reference }).IsUnique();
        builder.Property(x => x.Reference).HasMaxLength(100);
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.Property(x => x.ReviewedBy).HasMaxLength(100);
        builder.Property(x => x.ReviewEvidence).HasMaxLength(500);
        builder.HasOne<StockTransferLine>().WithMany().HasForeignKey(x => new { x.TenantId, x.TransferLineId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
