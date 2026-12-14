using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;
internal sealed class StockDocumentConfiguration : IEntityTypeConfiguration<StockDocument>
{
    public void Configure(EntityTypeBuilder<StockDocument> builder)
    {
        builder.ToTable("StockDocument", "operations", table => table.HasCheckConstraint("CK_StockDocument_Invariant", @"(""PostedBy"" IS NULL OR ""PostedBy"" <> ""CreatedBy"") AND (""PostedAt"" IS NULL OR ""CancelledAt"" IS NULL)"));
        builder.Property(item => item.CancelledBy).HasMaxLength(100);
        builder.Property(item => item.CancellationReason).HasMaxLength(240);
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Kind).HasMaxLength(20);
        builder.Property(item => item.Reference).HasMaxLength(100);
        builder.Property(item => item.Reason).HasMaxLength(240);
        builder.Property(item => item.ReasonCode).HasMaxLength(20);
        builder.Property(item => item.Canonical).HasMaxLength(200000);
        builder.Property(item => item.PostedBy).HasMaxLength(100);
        builder.Property(item => item.ApprovalEvidence).HasMaxLength(240);
        builder.HasIndex(item => new { item.TenantId, item.LegalOwnerId, item.Kind, item.Reference }).IsUnique().HasFilter("\"CancelledAt\" IS NULL");
        builder.HasOne<LegalOwner>().WithMany().HasForeignKey(item => new { item.TenantId, item.LegalOwnerId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StockLocation>().WithMany().HasForeignKey(item => new { item.TenantId, item.LocationId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(item => item.Lines).WithOne().HasForeignKey(item => new { item.TenantId, item.DocumentId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(item => item.Lines).AutoInclude();
    }
}
