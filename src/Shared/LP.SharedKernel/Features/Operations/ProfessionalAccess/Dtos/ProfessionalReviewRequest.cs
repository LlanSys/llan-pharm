namespace LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;

public sealed record ProfessionalReviewRequest(Guid OperationId, Guid CredentialId, string Evidence);
