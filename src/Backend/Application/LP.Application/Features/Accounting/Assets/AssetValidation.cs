using LP.Domain.Features.Accounting.Assets.Enums;

namespace LP.Application.Features.Accounting.Assets;

internal static class AssetValidation
{
    public static bool IsAssetStatusFilter(string? value)
    {
        return value is null || IsNamed<AssetStatus>(value);
    }

    public static bool IsDisposalStatusFilter(string? value)
    {
        return value is null || IsNamed<AssetDisposalStatus>(value);
    }

    public static bool IsDisposalKind(string? value)
    {
        return value is not null && IsNamed<AssetDisposalKind>(value);
    }

    /// <summary>Names only: a number in text would parse as an enum value too.</summary>
    private static bool IsNamed<T>(string value)
        where T : struct, Enum
    {
        return Enum.GetNames<T>().Contains(value, StringComparer.Ordinal);
    }
}
