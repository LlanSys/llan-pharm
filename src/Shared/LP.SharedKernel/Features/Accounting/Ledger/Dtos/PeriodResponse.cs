namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record PeriodResponse(Guid Id, int Year, int Number, DateOnly StartDate, DateOnly EndDate, string Status,
    DateTimeOffset? ClosedAt, string? ClosedBy, DateTimeOffset? ReopenedAt, string? ReopenReason);
