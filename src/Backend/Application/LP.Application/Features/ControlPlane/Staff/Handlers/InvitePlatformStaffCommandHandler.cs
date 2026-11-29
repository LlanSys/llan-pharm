using MediatR;
using LP.Application.Features.ControlPlane.Staff.Commands;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Staff;

namespace LP.Application.Features.ControlPlane.Staff.Handlers;

internal sealed class InvitePlatformStaffCommandHandler(IPlatformStaffService service) : IRequestHandler<InvitePlatformStaffCommand, AppResponse<bool>>
{
    public Task<AppResponse<bool>> Handle(InvitePlatformStaffCommand request, CancellationToken cancellationToken)
    {
        return service.InviteAsync(request.UserId, request.Request, cancellationToken);
    }
}
