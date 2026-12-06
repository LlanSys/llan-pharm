using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Users.Dtos;
namespace LP.Application.Features.ControlPlane.Demo;
public sealed record EnterDemoCommand(string ActorId, bool ReadOnly = false) : IRequest<AppResponse<LoginResponse>>, INoCacheInvalidation;
