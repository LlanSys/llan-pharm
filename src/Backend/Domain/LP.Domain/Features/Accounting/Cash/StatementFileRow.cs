namespace LP.Domain.Features.Accounting.Cash;

/// <summary>One statement row. Money in is positive and money out is negative.</summary>
public sealed record StatementFileRow(DateOnly Date, string Description, string? Reference, decimal Amount);
