namespace LP.SharedKernel.Features.Accounting.Assets.Dtos;

/// <summary>Month is the first day of the month to charge.</summary>
public sealed record DepreciationDueResponse(DateOnly Month, int AssetCount, decimal Amount);
