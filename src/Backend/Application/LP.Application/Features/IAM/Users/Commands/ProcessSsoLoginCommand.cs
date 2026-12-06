using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;

namespace LP.Application.Features.IAM.Users.Commands;

public sealed record ProcessSsoLoginCommand(
    string Provider, string ProviderKey, Guid? InvitationId = null, string? InvitationToken = null, string? VerifiedEmail = null)
    : IRequest<AppResponse<string>>, INoCacheInvalidation;
