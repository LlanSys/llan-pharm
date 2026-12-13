using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Enums;

namespace LP.Application.Features.Accounting.Ledger;

internal static class LedgerValidation
{
    private static readonly DateOnly Earliest = new(2000, 1, 1);
    private static readonly DateOnly Latest = new(2100, 12, 31);

    public static bool IsAccountType(string? value)
    {
        return Enum.TryParse<AccountType>(value, false, out var type) && Enum.IsDefined(type);
    }

    public static bool IsJournalStatusFilter(string? value)
    {
        return value is null || (Enum.TryParse<JournalStatus>(value, false, out var status) && Enum.IsDefined(status));
    }

    public static bool IsPostingRole(string? value)
    {
        return value is not null && PostingRoles.All.Contains(value, StringComparer.Ordinal);
    }

    public static bool IsLedgerDate(DateOnly value)
    {
        return value >= Earliest && value <= Latest;
    }

    public static bool IsRange(DateOnly from, DateOnly to)
    {
        return IsLedgerDate(from) && IsLedgerDate(to) && from <= to && to <= from.AddYears(10);
    }

    public static bool IsOneSided(decimal debit, decimal credit)
    {
        return LedgerAmounts.IsValid(debit) && LedgerAmounts.IsValid(credit) && ((debit > 0 && credit == 0) || (credit > 0 && debit == 0));
    }
}
