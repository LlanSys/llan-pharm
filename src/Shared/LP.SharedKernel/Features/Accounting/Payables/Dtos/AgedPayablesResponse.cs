namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

public sealed record AgedPayablesResponse(Guid BookId, DateOnly AsAt, IReadOnlyList<AgedPayablesRow> Rows, AgedPayablesRow Totals);
