using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;
internal sealed class FormulationComponentConfiguration : IEntityTypeConfiguration<FormulationComponent>
{
    public void Configure(EntityTypeBuilder<FormulationComponent> builder)
    {
        builder.ToTable("FormulationComponent", "operations", table => table.HasCheckConstraint("CK_FormulationComponent_Invariant", @"""Numerator"" > 0 AND ""Denominator"" > 0"));
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.NumeratorUnit).HasMaxLength(20);
        builder.Property(item => item.DenominatorUnit).HasMaxLength(20);
        builder.Property(item => item.Numerator).HasPrecision(20, 6);
        builder.Property(item => item.Denominator).HasPrecision(20, 6);
        builder.HasOne<CatalogIngredient>().WithMany().HasForeignKey(item => new { item.TenantId, item.IngredientId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
