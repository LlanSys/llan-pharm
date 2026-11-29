using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;
internal sealed class CatalogIngredientConfiguration : IEntityTypeConfiguration<CatalogIngredient>
{
    public void Configure(EntityTypeBuilder<CatalogIngredient> builder)
    {
        builder.ToTable("CatalogIngredient", "operations");
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Code).HasMaxLength(40);
        builder.Property(item => item.Name).HasMaxLength(160);
        builder.HasIndex(item => new { item.TenantId, item.Code }).IsUnique();
    }
}
