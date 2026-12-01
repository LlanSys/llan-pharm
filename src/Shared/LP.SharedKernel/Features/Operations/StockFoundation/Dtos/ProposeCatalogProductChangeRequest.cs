namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record ProposeCatalogProductChangeRequest(Guid OperationId, int ExpectedVersion, string Action, CatalogProductTerms? Terms, string Reason);
