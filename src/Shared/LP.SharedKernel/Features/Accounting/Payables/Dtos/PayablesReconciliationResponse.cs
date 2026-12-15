namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

public sealed record PayablesReconciliationResponse(Guid BookId, DateOnly AsAt, IReadOnlyList<PayablesReconciliationRow> Rows);
