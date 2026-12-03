using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

namespace LP.Infrastructure.Configuration;

public sealed class ClinicalDiagnosisCatalogSettings
{
    public const string SectionName = "ClinicalDiagnosisCatalog";
    public DiagnosisCatalogEntry[] Entries { get; init; } = [];
}
