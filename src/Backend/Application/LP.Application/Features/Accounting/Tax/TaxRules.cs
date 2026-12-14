using System.Text.RegularExpressions;
using LP.Domain.Features.Accounting.Tax.Entities;
using LP.Domain.Features.Accounting.Tax.Enums;

namespace LP.Application.Features.Accounting.Tax;

internal static partial class TaxRules
{
    public static bool IsTreatment(string? value)
    {
        return Enum.TryParse<TaxTreatment>(value, false, out var treatment) && Enum.IsDefined(treatment);
    }

    public static bool IsRounding(string? value)
    {
        return Enum.TryParse<TaxRounding>(value, false, out var rounding) && Enum.IsDefined(rounding);
    }

    public static bool IsDirection(string? value)
    {
        return Enum.TryParse<TaxDirection>(value, false, out var direction) && Enum.IsDefined(direction);
    }

    public static bool IsRate(decimal value)
    {
        return TaxRate.IsValidRate(value);
    }

    public static bool IsKraTaxType(string? value)
    {
        return string.IsNullOrWhiteSpace(value) || ItemCode().IsMatch(value.Trim()) && value.Trim().Length <= 4;
    }

    public static bool IsItemCode(string? value, int length)
    {
        return string.IsNullOrWhiteSpace(value) || ItemCode().IsMatch(value.Trim()) && value.Trim().Length <= length;
    }

    [GeneratedRegex("^[A-Za-z0-9]+$")]
    private static partial Regex ItemCode();
}
