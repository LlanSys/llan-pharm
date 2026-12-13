namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

/// <summary>
/// Why a standalone stock adjustment changed quantity. Accounting posts each code to its own account, so losses by
/// expiry, damage and theft stay separate.
/// </summary>
public static class StockAdjustmentReasonCodes
{
    public const string Expiry = "Expiry";
    public const string Damage = "Damage";
    public const string Theft = "Theft";
    public const string Found = "Found";
    public const string Correction = "Correction";

    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly([Expiry, Damage, Theft, Found, Correction]);

    /// <summary>Codes that only ever reduce stock.</summary>
    public static bool OnlyDecreases(string? code)
    {
        return code is Expiry or Damage or Theft;
    }

    /// <summary>Codes that only ever add stock.</summary>
    public static bool OnlyIncreases(string? code)
    {
        return code is Found;
    }

    public static string Label(string code)
    {
        return code switch
        {
            Expiry => "Expired stock",
            Damage => "Damaged stock",
            Theft => "Theft or unexplained loss",
            Found => "Stock found",
            Correction => "Count correction",
            _ => code
        };
    }
}
