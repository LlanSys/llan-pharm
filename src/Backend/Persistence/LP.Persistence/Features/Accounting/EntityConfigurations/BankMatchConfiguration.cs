using LP.Domain.Features.Accounting.Cash.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class BankMatchConfiguration : IEntityTypeConfiguration<BankMatch>
{
    public void Configure(EntityTypeBuilder<BankMatch> builder)
    {
        builder.ToTable("BankMatch", "accounting");
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.UndoneBy).HasMaxLength(100);
        builder.HasIndex(item => new { item.TenantId, item.CashAccountId, item.CreatedAt });
        builder.HasMany(item => item.Items).WithOne().HasForeignKey(item => new { item.TenantId, item.MatchId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(item => item.Items).HasField("_items").UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
        builder.HasOne<CashAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.CashAccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
