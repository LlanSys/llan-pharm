namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record AllocationDeliveryResponse(IReadOnlyDictionary<string, string> VerificationKeys, StockSignedEnvelope Delivery);
