namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

/// <summary>A statement line. Money in is positive. DraftTransactionId is the draft that already explains it, when there is one.</summary>
public sealed record StatementLineResponse(Guid Id, DateOnly Date, string Description, string? Reference, decimal Amount, bool IsBroughtForward, Guid? DraftTransactionId);
