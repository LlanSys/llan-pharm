using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

namespace LP.Application.Features.Operations.ClinicalIntake;

public interface IClinicalDiagnosisCatalog
{
    IReadOnlyList<DiagnosisCatalogEntry> Search(string system, string query);
    DiagnosisCatalogEntry? Find(string key);
}
