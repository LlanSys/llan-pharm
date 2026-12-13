namespace LP.Domain.Features.Operations.Contracts;

public sealed record BranchReference(Guid Id, string Code, string Name, Guid LegalOwnerId, bool IsActive);
