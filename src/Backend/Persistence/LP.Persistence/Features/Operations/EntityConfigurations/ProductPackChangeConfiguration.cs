using LP.Domain.Features.Operations.StockFoundation.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class ProductPackChangeConfiguration : IEntityTypeConfiguration<ProductPackChange>
{
    public void Configure(EntityTypeBuilder<ProductPackChange> builder)
    {
        builder.ToTable("ProductPackChange", "operations", table =>
        {
            table.HasCheckConstraint("CK_ProductPackChange_Proposal", """
                ("Action" = 'Revise' AND "ProposedName" IS NOT NULL AND "ProposedUnits" IS NOT NULL AND "ProposedUnits" BETWEEN 1 AND 1000000000)
                OR ("Action" = 'Retire' AND "ProposedName" IS NULL AND "ProposedUnits" IS NULL)
                """);

            table.HasCheckConstraint("CK_ProductPackChange_Review", """
                ("ReviewOperationId" IS NULL AND "Approved" IS NULL AND "ReviewedBy" IS NULL AND "ReviewedAt" IS NULL AND "ReviewEvidence" IS NULL AND "ReplacementId" IS NULL)
                OR ("ReviewOperationId" IS NOT NULL AND "Approved" IS NOT NULL AND "ReviewedBy" IS NOT NULL AND "ReviewedBy" <> "CreatedBy"
                    AND "ReviewedAt" IS NOT NULL AND "ReviewEvidence" IS NOT NULL
                    AND (("Action" = 'Revise' AND "Approved" AND "ReplacementId" IS NOT NULL)
                        OR (("Action" = 'Retire' OR NOT "Approved") AND "ReplacementId" IS NULL)))
                """);
        });

        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.TenantId, x.OperationId }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.ReviewOperationId }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.PackId, x.Id });
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.Property(x => x.Action).HasMaxLength(20);
        builder.Property(x => x.ProposedName).HasMaxLength(100);
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.Property(x => x.ReviewedBy).HasMaxLength(100);
        builder.Property(x => x.ReviewEvidence).HasMaxLength(500);
        builder.HasOne(x => x.Pack).WithMany().HasForeignKey(x => new { x.TenantId, x.PackId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ProductPack>().WithMany().HasForeignKey(x => new { x.TenantId, x.ReplacementId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
