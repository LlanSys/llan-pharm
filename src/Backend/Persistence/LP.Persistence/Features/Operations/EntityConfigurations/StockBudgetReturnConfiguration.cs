using LP.Domain.Features.Operations.StockAuthority.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class StockBudgetReturnConfiguration : IEntityTypeConfiguration<StockBudgetReturn>
{
    public void Configure(EntityTypeBuilder<StockBudgetReturn> builder)
    {
        builder.ToTable("StockBudgetReturn", "operations", table => table.HasCheckConstraint("CK_StockBudgetReturn_Quantity",
            "\"AllocationCount\" BETWEEN 1 AND 5000 AND \"ManifestHash\" ~ '^[0-9A-F]{64}$'"));

        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.TenantId, x.WindowId, x.Id });
        builder.HasIndex(x => new { x.TenantId, x.WindowId }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.DeviceId, x.CompletedAt });
        builder.Property(x => x.ManifestHash).HasMaxLength(64);
        builder.Property(x => x.Canonical).HasMaxLength(12000);
        builder.Property(x => x.Reason).HasMaxLength(1000);
        builder.Property(x => x.KeyId).HasMaxLength(80);
        builder.Property(x => x.Payload).HasMaxLength(4000);
        builder.Property(x => x.Signature).HasMaxLength(100);
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.HasOne<StockAuthorityWindow>().WithMany().HasForeignKey(x => new { x.TenantId, x.WindowId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
