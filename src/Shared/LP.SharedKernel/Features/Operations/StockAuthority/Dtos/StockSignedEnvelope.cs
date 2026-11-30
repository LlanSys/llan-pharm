namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record StockSignedEnvelope(string KeyId, string Payload, string Signature);
