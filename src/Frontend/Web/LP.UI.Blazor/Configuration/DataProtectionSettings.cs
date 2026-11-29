namespace LP.UI.Blazor.Configuration;

internal sealed class DataProtectionSettings
{
    public const string SectionName = "DataProtection";

    public string ApplicationName { get; init; } = "LlanPharm";
    public string? KeysPath { get; init; }
}
