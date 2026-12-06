using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;
using System.Collections.Generic;

namespace LP.Application.Features.IAM.Users.Queries;

public record GetPasskeysQuery : IRequest<AppResponse<IReadOnlyList<PasskeyResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Passkey credentials are security-sensitive and must show current registration and removal state.";
}
