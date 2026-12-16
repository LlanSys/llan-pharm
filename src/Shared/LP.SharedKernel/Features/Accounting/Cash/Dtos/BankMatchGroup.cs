namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

/// <summary>Lines that are the same money. Both sides add up to the same amount.</summary>
public sealed record BankMatchGroup(IReadOnlyList<Guid> StatementLineIds, IReadOnlyList<Guid> LedgerLineIds);
