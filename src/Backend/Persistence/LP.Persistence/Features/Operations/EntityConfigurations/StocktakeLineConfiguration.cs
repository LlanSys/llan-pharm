using LP.Domain.Features.Operations.StockFoundation.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class StocktakeLineConfiguration : IEntityTypeConfiguration<StocktakeLine>
{
    public void Configure(EntityTypeBuilder<StocktakeLine> builder)
    {
        builder.ToTable("StocktakeLine", "operations", table => table.HasCheckConstraint("CK_StocktakeLine_Count", """
            "CutoffQuantity" >= 0 AND "ObservationExpected" >= 0 AND "ObservationMovementCount" >= 0
            AND ("CountedQuantity" IS NULL OR "CountedQuantity" >= 0)
            AND ("Reason" IS NULL OR ("CountedQuantity" IS NOT NULL AND "CountedQuantity" <> "ObservationExpected"))
            """));

        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.TenantId, x.StocktakeId, x.BatchId }).IsUnique();
        builder.Property(x => x.Lot).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(240);
        builder.Property(x => x.BaseUnit).HasMaxLength(30);
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.Property(x => x.Reason).HasMaxLength(30);
        builder.HasOne<StockBatch>().WithMany().HasForeignKey(x => new { x.TenantId, x.BatchId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
