namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record ProposeProductPackChangeRequest(Guid OperationId, string Action, string? Name,
    long? UnitsPerPack, string Reason);
