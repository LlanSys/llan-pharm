namespace LP.Infrastructure.Features.Operations.StockAuthority;

public sealed class StockAuthoritySettings
{
    public const string SectionName = "StockAuthority";
    public bool Enabled
    {
        get; set;
    }
    public string KeyId { get; set; } = "";
    public string PrivateKeyPkcs8 { get; set; } = "";
    public Dictionary<string, string> VerificationKeys { get; set; } = new(StringComparer.Ordinal);
}
