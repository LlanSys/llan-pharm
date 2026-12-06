using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.IAM.Users.Commands;

public sealed record InviteAdminUserCommand(string UserId, bool PlatformStaffWorkflow = false) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
