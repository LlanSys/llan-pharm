namespace LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;

public sealed record RecordProfessionalCredentialRequest(Guid OperationId, string ActorId, string Kind, string Registration, string Licence, DateTimeOffset ValidFrom, DateTimeOffset ValidUntil, string Evidence);
