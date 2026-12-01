using LP.Domain.Features.Operations.StockFoundation.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class CatalogProductChangeConfiguration : IEntityTypeConfiguration<CatalogProductChange>
{
    public void Configure(EntityTypeBuilder<CatalogProductChange> builder)
    {
        builder.ToTable("CatalogProductChange", "operations", table =>
        {
            table.HasCheckConstraint("CK_CatalogProductChange_Version", """
                "ExpectedVersion" BETWEEN 1 AND 2147483646
                AND ("PublishedVersion" IS NULL OR "PublishedVersion" = "ExpectedVersion" + 1)
                """);

            table.HasCheckConstraint("CK_CatalogProductChange_Review", """
                ("ReviewOperationId" IS NULL AND "Approved" IS NULL AND "ReviewedBy" IS NULL AND "ReviewedAt" IS NULL AND "ReviewEvidence" IS NULL AND "PublishedVersion" IS NULL)
                OR ("ReviewOperationId" IS NOT NULL AND "Approved" IS NOT NULL AND "ReviewedBy" IS NOT NULL AND "ReviewedBy" <> "CreatedBy"
                    AND "ReviewedAt" IS NOT NULL AND "ReviewEvidence" IS NOT NULL AND "Approved" = ("PublishedVersion" IS NOT NULL))
                """);
        });

        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.TenantId, x.OperationId }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.ReviewOperationId }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.ProductId, x.PublishedVersion }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.ProductId, x.Id });
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.Property(x => x.PreviousTerms).HasMaxLength(6000);
        builder.Property(x => x.ProposedTerms).HasMaxLength(6000);
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.Property(x => x.ReviewedBy).HasMaxLength(100);
        builder.Property(x => x.ReviewEvidence).HasMaxLength(500);
        builder.HasOne<CatalogProduct>().WithMany().HasForeignKey(x => new { x.TenantId, x.ProductId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
