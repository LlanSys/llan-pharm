namespace LP.Domain.Features.Accounting.Assets;

/// <summary>What a sold asset brought in: the price before VAT, its tax code if any, and where the money went.</summary>
public sealed record DisposalProceeds(decimal Net, Guid? TaxCodeId, Guid MoneyAccountId, Guid? MoneyBranchId, string? Reference);
