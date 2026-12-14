using LP.Domain.Features.Accounting.Stock.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class StockPostingLineConfiguration : IEntityTypeConfiguration<StockPostingLine>
{
    public void Configure(EntityTypeBuilder<StockPostingLine> builder)
    {
        builder.ToTable("StockPostingLine", "accounting", table =>
        {
            table.HasCheckConstraint("CK_StockPostingLine_Delta", @"""Delta"" <> 0");
            table.HasCheckConstraint("CK_StockPostingLine_Costs", @"(""UnitCost"" IS NULL OR ""UnitCost"" >= 0) AND (""SuppliedUnitCost"" IS NULL OR ""SuppliedUnitCost"" >= 0)");
        });
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Product).HasMaxLength(300).IsRequired();
        builder.Property(item => item.BaseUnit).HasMaxLength(40).IsRequired();
        builder.Property(item => item.ReasonCode).HasMaxLength(40);
        builder.Property(item => item.UnitCost).HasPrecision(18, 6);
        builder.Property(item => item.SuppliedUnitCost).HasPrecision(18, 6);
        builder.Property(item => item.SuppliedBy).HasMaxLength(100);
        builder.Ignore(item => item.EffectiveUnitCost);
        builder.HasIndex(item => new { item.TenantId, item.ItemId, item.LineNumber }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.ProductId });
    }
}
