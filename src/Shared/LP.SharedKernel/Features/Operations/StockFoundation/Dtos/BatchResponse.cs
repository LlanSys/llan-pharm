namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record BatchResponse(Guid Id, Guid LegalOwnerId, Guid ProductId, string Lot, DateOnly ExpiryDate, bool IsBlocked, string? RestrictionReason);
