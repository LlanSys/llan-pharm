namespace LP.SharedKernel.Features.Accounting.Assets.Dtos;

/// <summary>Month is the first day of the month charged.</summary>
public sealed record AssetChargeResponse(DateOnly Month, decimal Amount, Guid JournalId);
