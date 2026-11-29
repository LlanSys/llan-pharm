using MediatR;
using LP.Application.Features.ControlPlane.Staff.Commands;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Staff;

namespace LP.Application.Features.ControlPlane.Staff.Handlers;

internal sealed class UpdatePlatformStaffCommandHandler(IPlatformStaffService service) : IRequestHandler<UpdatePlatformStaffCommand, AppResponse<PlatformStaffResponse>>
{
    public Task<AppResponse<PlatformStaffResponse>> Handle(
        UpdatePlatformStaffCommand request,
        CancellationToken cancellationToken
    )
    {
        return service.UpdateAsync(request.UserId, request.Request, cancellationToken);
    }
}
