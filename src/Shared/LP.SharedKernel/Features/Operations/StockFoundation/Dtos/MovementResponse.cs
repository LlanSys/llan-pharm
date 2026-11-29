namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record MovementResponse(Guid Id, Guid OperationId, Guid LocationId, Guid BatchId, long Delta, string ProductSnapshot, string BaseUnit, decimal? BaseUnitCost, string ActorId, DateTimeOffset OccurredAt);
