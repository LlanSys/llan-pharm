namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

public sealed record PrepareVatSettlementRequest(Guid BookId, Guid PeriodId);
