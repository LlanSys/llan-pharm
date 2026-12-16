namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

/// <summary>Whether a customer can take on an amount of new credit now, with the figures behind the answer. Reason is set when not.</summary>
public sealed record CustomerCreditResponse(Guid CustomerId, string Code, decimal? CreditLimit, decimal Balance, decimal Overdue,
    decimal Requested, bool Allowed, string? Reason);
