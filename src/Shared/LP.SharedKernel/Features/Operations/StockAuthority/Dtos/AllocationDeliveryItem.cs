namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record AllocationDeliveryItem(StockSignedEnvelope Grant, string State, StockSignedEnvelope? ReturnReceipt = null, StockSignedEnvelope? SettlementReceipt = null);
