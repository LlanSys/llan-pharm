using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class StockTransferLineConfiguration : IEntityTypeConfiguration<StockTransferLine>
{
    public void Configure(EntityTypeBuilder<StockTransferLine> builder)
    {
        builder.ToTable("StockTransferLine", "operations", table => table.HasCheckConstraint("CK_StockTransferLine_Invariant", """
            "Quantity" > 0 AND ("Dispatched" IS NULL OR "Dispatched" BETWEEN 0 AND "Quantity")
            AND "Received" >= 0 AND "Lost" >= 0 AND "Disputed" >= 0
            AND "Received" + "Lost" + "Disputed" <= COALESCE("Dispatched", "Quantity")
            """));

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.ProductSnapshot).HasMaxLength(240);
        builder.Property(item => item.BaseUnit).HasMaxLength(30);
        builder.HasIndex(item => new { item.TenantId, item.TransferId, item.BatchId }).IsUnique();
        builder.HasOne<StockBatch>().WithMany().HasForeignKey(item => new { item.TenantId, item.BatchId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
