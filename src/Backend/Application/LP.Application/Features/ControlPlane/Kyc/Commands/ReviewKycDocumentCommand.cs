using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Kyc.Dtos;

namespace LP.Application.Features.ControlPlane.Kyc.Commands;

public sealed record ReviewKycDocumentCommand(Guid TenantId, Guid DocumentId, ReviewKycDocumentRequest Request)
    : IRequest<AppResponse<bool>>, INoCacheInvalidation;
