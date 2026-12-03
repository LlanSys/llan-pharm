namespace LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;

public sealed record RecordBranchPermitRequest(Guid OperationId, Guid BranchId, string Premises, string Licence, string Category, DateTimeOffset ValidFrom, DateTimeOffset ValidUntil, string Evidence);
