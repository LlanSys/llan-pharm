namespace LP.SharedKernel.Features.Accounting.Assets.Dtos;

/// <summary>
/// InServiceDate is the day the asset was ready for use. OpeningDepreciation and OpeningThrough carry depreciation from earlier records,
/// up to a month end, for an asset in use before these books start.
/// </summary>
public sealed record CreateFixedAssetRequest(Guid BookId, Guid CategoryId, Guid BranchId, string Code, string Name, string? SerialNumber,
    string? Reference, DateOnly AcquisitionDate, DateOnly InServiceDate, decimal Cost, decimal ResidualValue, int UsefulLifeMonths,
    decimal OpeningDepreciation, DateOnly? OpeningThrough);
