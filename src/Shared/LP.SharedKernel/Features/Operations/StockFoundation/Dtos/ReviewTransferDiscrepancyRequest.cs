namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record ReviewTransferDiscrepancyRequest(Guid OperationId, bool ConfirmLoss, string Evidence);
