using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;
internal sealed class InventoryEventConfiguration : IEntityTypeConfiguration<InventoryEvent>
{
    public void Configure(EntityTypeBuilder<InventoryEvent> builder)
    {
        builder.ToTable("InventoryEvent", "operations", table => table.HasCheckConstraint(
            "CK_InventoryEvent_ReceiptReference",
            "\"Kind\" <> 'TransferReceived' OR (\"Reference\" IS NOT NULL AND length(\"Reference\") > 0)"));

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Kind).HasMaxLength(40);
        builder.Property(item => item.Reference).HasMaxLength(100);
        builder.HasIndex(item => new { item.TenantId, item.Kind, item.SourceId, item.Reference })
            .IsUnique().HasFilter("\"Reference\" IS NOT NULL");
        // The ledger's stock feed reads events in recording order.
        builder.HasIndex(item => new { item.TenantId, item.CreatedAt });

        builder.Property(item => item.Canonical).HasMaxLength(200000);
    }
}
