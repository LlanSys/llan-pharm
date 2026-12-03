using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;
internal sealed class StockBatchConfiguration : IEntityTypeConfiguration<StockBatch>
{
    public void Configure(EntityTypeBuilder<StockBatch> builder)
    {
        builder.ToTable("StockBatch", "operations", table => table.HasCheckConstraint("CK_StockBatch_Recall", """
            ("RecalledAt" IS NULL AND "RecallReference" IS NULL)
            OR ("RecalledAt" IS NOT NULL AND "RecallReference" IS NOT NULL AND "IsBlocked")
            """));

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Lot).HasMaxLength(80);
        builder.Property(item => item.RestrictionReason).HasMaxLength(240);
        builder.Property(item => item.RecallReference).HasMaxLength(100);
        builder.HasIndex(item => new { item.TenantId, item.LegalOwnerId, item.ProductId, item.Lot }).IsUnique();
        builder.HasOne<LegalOwner>().WithMany().HasForeignKey(item => new { item.TenantId, item.LegalOwnerId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CatalogProduct>().WithMany().HasForeignKey(item => new { item.TenantId, item.ProductId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
