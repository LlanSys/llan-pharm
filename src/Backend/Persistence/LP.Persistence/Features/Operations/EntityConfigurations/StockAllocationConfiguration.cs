using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.Domain.Features.Operations.StockFoundation.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class StockAllocationConfiguration : IEntityTypeConfiguration<StockAllocation>
{
    public void Configure(EntityTypeBuilder<StockAllocation> builder)
    {
        builder.ToTable("StockAllocation", "operations", table => table.HasCheckConstraint("CK_StockAllocation_QuantityLifetime",
            "\"Quantity\" > 0 AND \"Quantity\" <= 1000000000 AND \"ExpiresAt\" > \"IssuedAt\" AND \"ExpiresAt\" <= \"IssuedAt\" + INTERVAL '12 hours'"));

        builder.Property(x => x.ConsumedQuantity).HasDefaultValue(0L);
        builder.ToTable("StockAllocation", "operations", t => t.HasCheckConstraint("CK_StockAllocation_Consumed", "\"ConsumedQuantity\" >= 0 AND \"ConsumedQuantity\" <= \"Quantity\""));
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.TenantId, x.Id });
        builder.HasIndex(x => new { x.TenantId, x.WindowId, x.Reference }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.LocationId, x.BatchId });
        builder.Property(x => x.Reference).HasMaxLength(100);
        builder.Property(x => x.Canonical).HasMaxLength(4000);
        builder.Property(x => x.KeyId).HasMaxLength(80);
        builder.Property(x => x.Payload).HasMaxLength(12000);
        builder.Property(x => x.Signature).HasMaxLength(100);
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.Property(x => x.RevokedBy).HasMaxLength(100);
        builder.Property(x => x.RevocationReason).HasMaxLength(1000);
        builder.HasOne(x => x.Window).WithMany().HasForeignKey(x => new { x.TenantId, x.WindowId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<StockLocation>().WithMany().HasForeignKey(x => new { x.TenantId, x.LocationId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<StockBatch>().WithMany().HasForeignKey(x => new { x.TenantId, x.BatchId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
