using System.Collections.Generic;
using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Stamps.Dtos;
using MediatR;

namespace LP.Application.Features.ControlPlane.Stamps.Commands;

public record CreateDeploymentStampCommand(CreateDeploymentStampRequest Request) : IRequest<AppResponse<DeploymentStampResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("stamps")];
}
