using System.ComponentModel.DataAnnotations;

namespace LP.Infrastructure.Configuration;

public sealed class PrescriptionEvidenceSettings
{
    public const string SectionName = "PrescriptionEvidence";
    public bool ScannerEnabled { get; init; }
    [Required] public string Host { get; init; } = "localhost";
    [Range(1, 65535)] public int Port { get; init; } = 13315;
    public bool UseTls { get; init; }
    [Range(5, 90)] public int TimeoutSeconds { get; init; } = 30;
    [Range(1, 168)] public int MaxDefinitionsAgeHours { get; init; } = 72;
}
