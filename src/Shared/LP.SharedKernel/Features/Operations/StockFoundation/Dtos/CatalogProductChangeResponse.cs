namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record CatalogProductChangeResponse(Guid Id, int ExpectedVersion, CatalogProductTerms PreviousTerms,
    CatalogProductTerms? ProposedTerms, string Reason, string PreparedBy, bool? Approved, string? ReviewedBy,
    string? ReviewEvidence, int? PublishedVersion);
