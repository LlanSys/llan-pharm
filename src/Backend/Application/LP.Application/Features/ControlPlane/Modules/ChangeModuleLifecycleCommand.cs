using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Modules.Dtos;
namespace LP.Application.Features.ControlPlane.Modules;
public sealed record ChangeModuleLifecycleCommand(Guid Id, ModuleLifecycleRequest Request, string ActorId) : IRequest<AppResponse<ModuleResponse>>, INoCacheInvalidation;
