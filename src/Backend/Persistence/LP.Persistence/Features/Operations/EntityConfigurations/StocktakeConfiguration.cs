using LP.Domain.Features.Operations.StockFoundation.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class StocktakeConfiguration : IEntityTypeConfiguration<Stocktake>
{
    public void Configure(EntityTypeBuilder<Stocktake> builder)
    {
        builder.ToTable("Stocktake", "operations", table => table.HasCheckConstraint("CK_Stocktake_Review", """
            ("ReviewedAt" IS NULL AND "ReviewedBy" IS NULL AND "ReviewEvidence" IS NULL AND "Approved" IS NULL)
            OR ("ReviewedAt" IS NOT NULL AND "ReviewedBy" IS NOT NULL AND "ReviewedBy" <> "CreatedBy"
                AND "ReviewEvidence" IS NOT NULL AND "Approved" IS NOT NULL AND (NOT "Approved" OR "SubmittedAt" IS NOT NULL))
            """));

        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.TenantId, x.Id });
        builder.HasIndex(x => new { x.TenantId, x.LocationId }).IsUnique().HasFilter("\"ReviewedAt\" IS NULL");
        builder.HasIndex(x => new { x.TenantId, x.LocationId, x.Reference }).IsUnique();
        builder.Property(x => x.Reference).HasMaxLength(100);
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.Property(x => x.ReviewedBy).HasMaxLength(100);
        builder.Property(x => x.ReviewEvidence).HasMaxLength(500);
        builder.HasOne<StockLocation>().WithMany().HasForeignKey(x => new { x.TenantId, x.LocationId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Lines).WithOne().HasForeignKey(x => new { x.TenantId, x.StocktakeId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(x => x.Lines).AutoInclude();
    }
}
