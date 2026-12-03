using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LP.Persistence.Features.Operations.EntityConfigurations;

internal sealed class PatientRecordConfiguration : IEntityTypeConfiguration<PatientRecord>
{
    public void Configure(EntityTypeBuilder<PatientRecord> builder)
    {
        builder.ToTable("PatientRecord", "operations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.HasIndex(x => new { x.TenantId, x.OperationId }).IsUnique();
        builder.HasAlternateKey(x => new { x.TenantId, x.Id });
        builder.Property(x => x.Name).HasMaxLength(160);
        builder.Property(x => x.SearchName).HasMaxLength(160);
        builder.HasIndex(x => new { x.TenantId, x.SearchName, x.Id });
    }
}
