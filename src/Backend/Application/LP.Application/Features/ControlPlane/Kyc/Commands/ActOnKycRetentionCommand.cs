using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Kyc.Dtos;
namespace LP.Application.Features.ControlPlane.Kyc.Commands;

public sealed record ActOnKycRetentionCommand(Guid TenantId, KycRetentionActionRequest Request) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
