using LP.Domain.Features.Operations.StockJournal.Entities;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class StockWindowSettlementConfiguration : IEntityTypeConfiguration<StockWindowSettlement>
{
    public void Configure(EntityTypeBuilder<StockWindowSettlement> builder)
    {
        builder.ToTable("StockWindowSettlement", "operations", t => t.HasCheckConstraint("CK_StockWindowSettlement_Bounds", "\"FinalSequence\" BETWEEN 0 AND 10000 AND \"AllocationCount\" BETWEEN 1 AND 5000 AND \"ManifestHash\" ~ '^[0-9A-F]{64}$' AND \"FinalHash\" ~ '^[0-9A-F]{64}$'"));
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.TenantId, x.WindowId, x.Id });
        builder.HasIndex(x => new { x.TenantId, x.WindowId }).IsUnique();
        builder.Property(x => x.Canonical).HasMaxLength(2000);
        builder.Property(x => x.ManifestHash).HasMaxLength(64);
        builder.Property(x => x.FinalHash).HasMaxLength(64);
        builder.HasOne<StockAuthorityWindow>().WithMany().HasForeignKey(x => new { x.TenantId, x.WindowId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.KeyId).HasMaxLength(80);
        builder.Property(x => x.Payload).HasMaxLength(12000);
        builder.Property(x => x.Signature).HasMaxLength(100);
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
    }
}
