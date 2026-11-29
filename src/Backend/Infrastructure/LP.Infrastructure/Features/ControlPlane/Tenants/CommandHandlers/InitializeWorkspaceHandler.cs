using MediatR;
using LP.Application.Features.ControlPlane.Tenants.Commands;
using LP.Application.Features.ControlPlane.Tenants.Contracts;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos;
namespace LP.Infrastructure.Features.ControlPlane.Tenants.CommandHandlers;
internal sealed class InitializeWorkspaceHandler(ITenantWorkspaceProvisioner provisioner) : IRequestHandler<InitializeWorkspaceCommand, AppResponse<WorkspaceSetupResponse>>
{
 public Task<AppResponse<WorkspaceSetupResponse>> Handle(InitializeWorkspaceCommand request, CancellationToken ct) => provisioner.InitializeAsync(request.TenantId, request.Request, request.ActorId, ct);
}
