namespace LP.SharedKernel.Features.Accounting.Assets.Dtos;

/// <summary>MonthlyDepreciation is the usual charge. DepreciatedTo is the month end the accumulated depreciation reaches.</summary>
public sealed record FixedAssetResponse(Guid Id, Guid BookId, string Code, string Name, Guid CategoryId, string Category, string AssetAccount,
    Guid BranchId, string? SerialNumber, string? Reference, DateOnly AcquisitionDate, DateOnly InServiceDate, decimal Cost, decimal ResidualValue,
    int UsefulLifeMonths, decimal OpeningDepreciation, DateOnly? OpeningThrough, decimal MonthlyDepreciation, decimal AccumulatedDepreciation,
    decimal CarryingAmount, DateOnly? DepreciatedTo, string Status, string PreparedById, string PreparedBy, DateTimeOffset CreatedAt,
    string? ApprovedBy, DateTimeOffset? ApprovedAt, DateOnly? DisposalDate);
