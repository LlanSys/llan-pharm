namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record CreateBatchRequest(Guid LegalOwnerId, Guid ProductId, string Lot, DateOnly? ExpiryDate,
    bool ExpiryNotApplicable = false);
