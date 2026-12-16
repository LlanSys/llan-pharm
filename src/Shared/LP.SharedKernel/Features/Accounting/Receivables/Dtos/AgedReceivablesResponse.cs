namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

public sealed record AgedReceivablesResponse(Guid BookId, DateOnly AsAt, IReadOnlyList<AgedReceivablesRow> Rows, AgedReceivablesRow Totals);
