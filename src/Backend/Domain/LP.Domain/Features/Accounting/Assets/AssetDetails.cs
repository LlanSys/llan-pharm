namespace LP.Domain.Features.Accounting.Assets;

/// <summary>What a person enters about an asset.</summary>
public sealed record AssetDetails(string Name, string? SerialNumber, string? Reference, DateOnly AcquisitionDate, DateOnly InServiceDate,
    decimal Cost, decimal ResidualValue, int UsefulLifeMonths, decimal OpeningDepreciation, DateOnly? OpeningThrough);
