namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record PeriodEventResponse(string Kind, DateTimeOffset OccurredAt, string By, string ByName, string? Reason,
    IReadOnlyList<string> Exceptions);
