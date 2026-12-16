namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

public sealed record ReceivablesReconciliationResponse(Guid BookId, DateOnly AsAt, IReadOnlyList<ReceivablesReconciliationRow> Rows);
