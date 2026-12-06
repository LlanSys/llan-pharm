using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.IAM.Users.Commands;

public sealed record DisableTotpCommand(string UserId, string DisabledBy)
    : IRequest<AppResponse<bool>>, INoCacheInvalidation;
