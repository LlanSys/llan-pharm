using LP.Domain.Features.Accounting.Ledger.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class PostingRoleMappingConfiguration : IEntityTypeConfiguration<PostingRoleMapping>
{
    public void Configure(EntityTypeBuilder<PostingRoleMapping> builder)
    {
        builder.ToTable("PostingRole", "accounting");
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Role).HasMaxLength(60).IsRequired();
        builder.HasIndex(item => new { item.TenantId, item.BookId, item.Role }).IsUnique();
        builder.HasOne<AccountingBook>().WithMany().HasForeignKey(item => new { item.TenantId, item.BookId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(item => new { item.TenantId, item.AccountId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
