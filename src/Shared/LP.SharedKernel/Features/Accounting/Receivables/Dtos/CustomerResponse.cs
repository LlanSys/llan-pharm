namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

/// <summary>
/// Balance is what the customer owes from posted documents, negative when they hold unused credit. DepositBalance is money held
/// for them and not used yet. AvailableCredit is the limit less the balance, empty when no limit is set.
/// </summary>
public sealed record CustomerResponse(Guid Id, Guid BookId, string Code, string Kind, string Name, string? KraPin, int PaymentTermsDays,
    decimal? CreditLimit, Guid ReceivablesAccountId, string ReceivablesAccount, bool IsActive, decimal Balance, decimal DepositBalance,
    decimal? AvailableCredit);
