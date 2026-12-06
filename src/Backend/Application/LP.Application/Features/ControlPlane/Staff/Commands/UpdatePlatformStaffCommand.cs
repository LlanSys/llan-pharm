using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Staff;

namespace LP.Application.Features.ControlPlane.Staff.Commands;

public sealed record UpdatePlatformStaffCommand(string UserId, UpdatePlatformStaffRequest Request) : IRequest<AppResponse<PlatformStaffResponse>>, INoCacheInvalidation;
