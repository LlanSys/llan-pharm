namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record StockDocumentLineResponse(Guid BatchId, long Delta, long? ExpectedQuantity, long EnteredQuantity, long PackFactor, decimal BaseUnitCost, string ProductSnapshot, string BaseUnit,
    Guid? PackId = null, int? PackVersion = null);
