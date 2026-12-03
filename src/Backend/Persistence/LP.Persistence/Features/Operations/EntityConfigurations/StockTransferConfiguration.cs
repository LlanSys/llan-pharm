using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;
internal sealed class StockTransferConfiguration : IEntityTypeConfiguration<StockTransfer>
{
    public void Configure(EntityTypeBuilder<StockTransfer> builder)
    {
        builder.ToTable("StockTransfer", "operations", table => table.HasCheckConstraint("CK_StockTransfer_Invariant", @"""SourceId"" <> ""DestinationId"" AND (""ApprovedBy"" IS NULL OR ""ApprovedBy"" <> ""CreatedBy"") AND (""IssuedAt"" IS NULL OR (""ApprovedAt"" IS NOT NULL AND ""CancelledAt"" IS NULL))"));
        builder.Property(item => item.CancelledBy).HasMaxLength(100);
        builder.Property(item => item.CancellationReason).HasMaxLength(240);
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Reference).HasMaxLength(100);
        builder.Property(item => item.Canonical).HasMaxLength(100000);
        builder.Property(item => item.ApprovedBy).HasMaxLength(100);
        builder.Property(item => item.ApprovalEvidence).HasMaxLength(240);
        builder.HasIndex(item => new { item.TenantId, item.LegalOwnerId, item.Reference }).IsUnique().HasFilter("\"CancelledAt\" IS NULL");
        builder.HasOne<LegalOwner>().WithMany().HasForeignKey(item => new { item.TenantId, item.LegalOwnerId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StockLocation>().WithMany().HasForeignKey(item => new { item.TenantId, item.SourceId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StockLocation>().WithMany().HasForeignKey(item => new { item.TenantId, item.DestinationId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(item => item.Lines).WithOne().HasForeignKey(item => new { item.TenantId, item.TransferId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(item => item.Lines).AutoInclude();
    }
}
