using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Features.IAM.Users.Contracts.Interfaces;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.IAM.Users.Queries;

public sealed record GetCurrentUserProfilePictureQuery(string UserId)
    : IRequest<AppResponse<ProfilePictureFile>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The profile picture is a private asset that changes on upload and must not be served stale across users.";




}
