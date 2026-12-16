namespace LP.Application.Features.Accounting.Posting;

/// <summary>One branch's share of a settlement: what its customers paid and the fee the provider kept from it.</summary>
public sealed record SettlementLine(Guid BranchId, decimal GrossAmount, decimal FeeAmount);
