using LP.Domain.Features.Operations.StockJournal.Entities;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class StockConsumptionEntryConfiguration : IEntityTypeConfiguration<StockConsumptionEntry>
{
    public void Configure(EntityTypeBuilder<StockConsumptionEntry> builder)
    {
        builder.ToTable("StockConsumptionEntry", "operations", t => t.HasCheckConstraint("CK_StockConsumptionEntry_Sequence", "\"Sequence\" BETWEEN 1 AND 10000 AND \"Hash\" ~ '^[0-9A-F]{64}$' AND \"PreviousHash\" ~ '^[0-9A-F]{64}$'"));
        builder.Property(x => x.ActorId).HasMaxLength(100);
        builder.Property(x => x.Reference).HasMaxLength(100);
        builder.HasIndex(x => new { x.TenantId, x.WindowId, x.Reference }).IsUnique();
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.TenantId, x.WindowId, x.Sequence }).IsUnique();
        builder.Property(x => x.Hash).HasMaxLength(64);
        builder.Property(x => x.PreviousHash).HasMaxLength(64);
        builder.Property(x => x.Payload).HasMaxLength(40000);
        builder.Property(x => x.Signature).HasMaxLength(100);
        builder.HasOne<OfflineStaffAuthority>().WithMany().HasForeignKey(x => new { x.TenantId, x.WindowId, x.AuthorityId }).HasPrincipalKey(x => new { x.TenantId, x.WindowId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
    }
}
