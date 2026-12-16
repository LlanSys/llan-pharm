using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Receivables.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Accounting.EntityConfigurations;

internal sealed class SourcePostingConfiguration : IEntityTypeConfiguration<SourcePosting>
{
    public void Configure(EntityTypeBuilder<SourcePosting> builder)
    {
        builder.ToTable("SourcePosting", "accounting", table =>
        {
            table.HasCheckConstraint("CK_SourcePosting_Total", @"""Total"" >= 0");
            table.HasCheckConstraint("CK_SourcePosting_Posted", @"(""Status"" = 'Posted') = (""PostedAt"" IS NOT NULL)");
            table.HasCheckConstraint("CK_SourcePosting_Original", @"(""Kind"" = 'SaleReturn') = (""OriginalKey"" IS NOT NULL)");
        });

        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.TenantId, item.Id });
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(100);
        builder.Property(item => item.Kind).HasMaxLength(60).IsRequired();
        builder.Property(item => item.SourceKey).HasMaxLength(200).IsRequired();
        builder.Property(item => item.OriginalKey).HasMaxLength(200);
        builder.Property(item => item.Reference).HasMaxLength(60).IsRequired();
        builder.Property(item => item.Total).HasPrecision(18, 2);
        builder.Property(item => item.Payload).IsRequired();
        builder.Property(item => item.Status).HasMaxLength(20);
        builder.Property(item => item.StatusReason).HasMaxLength(SourcePosting.ReasonLength);
        builder.Ignore(item => item.IsOpen);
        builder.HasIndex(item => new { item.TenantId, item.Kind, item.SourceKey }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.LegalOwnerId, item.Status, item.RecordedAt });
        builder.HasIndex(item => new { item.TenantId, item.OriginalKey });
        builder.HasOne<Journal>().WithMany().HasForeignKey(item => new { item.TenantId, item.JournalId }).HasPrincipalKey(parent => new { parent.TenantId, parent.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
