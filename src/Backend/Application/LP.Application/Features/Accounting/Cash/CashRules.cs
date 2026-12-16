using LP.Domain.Features.Accounting.Cash.Enums;

namespace LP.Application.Features.Accounting.Cash;

internal static class CashRules
{
    public static bool IsAccountKind(string? value)
    {
        return Enum.TryParse<CashAccountKind>(value, false, out var kind) && Enum.IsDefined(kind);
    }

    public static bool IsTransactionKind(string? value)
    {
        return Enum.TryParse<CashTransactionKind>(value, false, out var kind) && Enum.IsDefined(kind);
    }

    public static bool IsStatus(string? value)
    {
        return Enum.TryParse<CashTransactionStatus>(value, false, out var status) && Enum.IsDefined(status);
    }
}
