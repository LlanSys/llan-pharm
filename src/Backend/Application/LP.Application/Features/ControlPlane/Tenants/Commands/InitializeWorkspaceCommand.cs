using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos;
namespace LP.Application.Features.ControlPlane.Tenants.Commands;
public sealed record InitializeWorkspaceCommand(Guid TenantId, InitializeWorkspaceRequest Request, string ActorId) : IRequest<AppResponse<WorkspaceSetupResponse>>, INoCacheInvalidation;
