namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record OwnedBranchResponse(Guid Id, string Code, string Name, Guid? LegalOwnerId, string TimeZoneId, bool IsActive);
