namespace LP.Application.Features.Accounting.Ledger;

/// <summary>Starting asset categories for the pharmacy chart. The lives are common starting points and are editable.</summary>
internal static class AssetCategoryTemplate
{
    public static IReadOnlyList<(string Name, string AccountCode, int UsefulLifeMonths)> Categories { get; } =
    [
        ("Fixtures, fittings and equipment", "1510", 96),
        ("Cold-chain equipment", "1520", 84),
        ("Computers and point-of-sale equipment", "1530", 36)
    ];
}
