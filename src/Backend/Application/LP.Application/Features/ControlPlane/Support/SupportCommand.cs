using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Support;
namespace LP.Application.Features.ControlPlane.Support;
public sealed record SupportCommand(string Action, Guid? GrantId, SupportRequest? Request) : IRequest<AppResponse<SupportResult>>, INoCacheInvalidation;
