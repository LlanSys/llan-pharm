using LP.Application.Features.Operations.ClinicalIntake;
using LP.Infrastructure.Configuration;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using Microsoft.Extensions.Options;

namespace LP.Infrastructure.Features.Operations.ClinicalIntake;

internal sealed class ClinicalDiagnosisCatalog(IOptions<ClinicalDiagnosisCatalogSettings> options)
    : IClinicalDiagnosisCatalog
{
    private readonly IReadOnlyDictionary<string, DiagnosisCatalogEntry> _entries =
        options.Value.Entries.ToDictionary(item => item.Key, StringComparer.Ordinal);

    public IReadOnlyList<DiagnosisCatalogEntry> Search(string system, string query)
    {
        return _entries.Values.Where(item => item.System == system
                && (item.Code.StartsWith(query, StringComparison.OrdinalIgnoreCase)
                    || item.Display.Contains(query, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(item => item.Code, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Release, StringComparer.Ordinal)
            .Take(25).ToArray();
    }

    public DiagnosisCatalogEntry? Find(string key)
    {
        return _entries.GetValueOrDefault(key);
    }

    internal static bool IsValid(ClinicalDiagnosisCatalogSettings settings)
    {
        if (settings.Entries is not { Length: <= 50_000 } entries)
        {
            return false;
        }

        return entries.All(x => x is not null && x.System is "ICD-10" or "ICD-11"
                && InRange(x.Key, 120) && InRange(x.Release, 80) && InRange(x.Code, 160)
                && InRange(x.Display, 240) && InRange(x.Source, 240) && InRange(x.ApprovalReference, 160))
            && entries.Select(x => x.Key).Distinct(StringComparer.Ordinal).Count() == entries.Length;
    }

    private static bool InRange(string? value, int max)
    {
        return !string.IsNullOrWhiteSpace(value) && value.Length <= max && value == value.Trim();
    }
}
