using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed record RecordProfessionalCredentialCommand(RecordProfessionalCredentialRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
