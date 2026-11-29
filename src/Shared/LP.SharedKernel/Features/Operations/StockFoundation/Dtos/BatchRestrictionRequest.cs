namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record BatchRestrictionRequest(Guid OperationId, bool IsBlocked, string Reason);
