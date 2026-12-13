namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record LedgerPage<T>(IReadOnlyList<T> Items, bool HasMore);
