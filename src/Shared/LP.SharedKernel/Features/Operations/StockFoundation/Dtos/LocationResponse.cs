namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record LocationResponse(Guid Id, Guid BranchId, Guid LegalOwnerId, string Code, string Name, string Kind);
