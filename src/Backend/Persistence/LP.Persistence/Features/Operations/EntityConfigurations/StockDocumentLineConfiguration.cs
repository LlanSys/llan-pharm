using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;
internal sealed class StockDocumentLineConfiguration : IEntityTypeConfiguration<StockDocumentLine>
{
    public void Configure(EntityTypeBuilder<StockDocumentLine> builder)
    {
        builder.ToTable("StockDocumentLine", "operations", table => table.HasCheckConstraint("CK_StockDocumentLine_Invariant", @"""Delta"" <> 0 AND ""PackFactor"" > 0 AND ""BaseUnitCost"" >= 0"));
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.ProductSnapshot).HasMaxLength(240);
        builder.Property(item => item.BaseUnit).HasMaxLength(30);
        builder.Property(item => item.BaseUnitCost).HasPrecision(20, 6);
        builder.HasIndex(item => new { item.TenantId, item.DocumentId, item.BatchId }).IsUnique();
        builder.HasOne(x => x.Pack).WithMany().HasForeignKey(x => new { x.TenantId, x.PackId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<StockBatch>().WithMany().HasForeignKey(item => new { item.TenantId, item.BatchId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
