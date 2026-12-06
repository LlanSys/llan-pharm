using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
namespace LP.Application.Features.ControlPlane.Demo;
public sealed record ResetDemoCommand(string ActorId) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
