namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

/// <summary>
/// Kind is Credit or Scheme. An empty CreditLimit means no limit. ReceivablesAccountId is optional: the book's trade or scheme
/// receivables account is used when it is empty.
/// </summary>
public sealed record CreateCustomerRequest(Guid BookId, string Code, string Kind, string Name, string? KraPin, int PaymentTermsDays,
    decimal? CreditLimit, Guid? ReceivablesAccountId);
