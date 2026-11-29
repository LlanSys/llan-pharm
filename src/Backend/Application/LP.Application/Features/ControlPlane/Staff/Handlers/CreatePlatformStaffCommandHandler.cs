using MediatR;
using LP.Application.Features.ControlPlane.Staff.Commands;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Staff;

namespace LP.Application.Features.ControlPlane.Staff.Handlers;

internal sealed class CreatePlatformStaffCommandHandler(IPlatformStaffService service) : IRequestHandler<CreatePlatformStaffCommand, AppResponse<PlatformStaffResponse>>
{
    public Task<AppResponse<PlatformStaffResponse>> Handle(
        CreatePlatformStaffCommand request,
        CancellationToken cancellationToken
    )
    {
        return service.CreateAsync(request.Request, cancellationToken);
    }
}
