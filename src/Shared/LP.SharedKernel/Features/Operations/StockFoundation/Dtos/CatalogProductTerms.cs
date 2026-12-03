namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record CatalogProductTerms(string Name, string Source, string SourceVersion, string PermittedUse,
    bool AllowsUndatedLots, long? SealedContainerUnits, long? SupplyPackUnits, bool AllowsOpenedContainerReview);
