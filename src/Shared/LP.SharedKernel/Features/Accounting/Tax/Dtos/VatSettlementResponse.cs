namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

public sealed record VatSettlementResponse(Guid Id, Guid BookId, Guid PeriodId, int Year, int PeriodNumber, DateOnly PeriodEnd,
    decimal OutputBalance, decimal InputBalance, decimal NetPayable, string Status, string CreatedBy, DateTimeOffset CreatedAt,
    string? PostedBy, DateTimeOffset? PostedAt, Guid? JournalId);
