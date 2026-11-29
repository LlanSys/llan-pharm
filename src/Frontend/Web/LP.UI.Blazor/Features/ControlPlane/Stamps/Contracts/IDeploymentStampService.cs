using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Stamps.Dtos;

namespace LP.UI.Blazor.Features.ControlPlane.Stamps.Contracts;

public interface IDeploymentStampService
{
    Task<AppResponse<List<DeploymentStampResponse>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<AppResponse<DeploymentStampResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AppResponse<DeploymentStampResponse>> CreateAsync(CreateDeploymentStampRequest request, CancellationToken cancellationToken = default);
    Task<AppResponse<DeploymentStampResponse>> UpdateAsync(Guid id, UpdateDeploymentStampRequest request, CancellationToken cancellationToken = default);
}
