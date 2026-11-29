using LP.Application.Contracts.Interfaces.Common;
using LP.Domain.Features.Shared.Contracts;
using LP.SharedKernel.Dtos.Common;
using MediatR;
using LP.SharedKernel.Features.Shared.OrgSettings;
using System.Net;

namespace LP.Application.Features.Shared.OrgSettings.CommandHandlers;

internal sealed class DeleteOrgSettingHandler(ISharedUnitOfWork unitOfWork)
    : IRequestHandler<DeleteOrgSettingCommand, AppResponse<bool>>
{
    public async Task<AppResponse<bool>> Handle(DeleteOrgSettingCommand request, CancellationToken cancellationToken)
    {
        var setting = await unitOfWork.OrgSettingRepository.FindByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);

        if (setting is null)
            return AppResponses.Failure<bool>("Tenant setting not found.");

        if (OrganizationSettingCatalog.Find(setting.Key) is not null)
        {
            return AppResponses.Failure<bool>("Use Reset To Default for supported organization settings.");
        }

        await unitOfWork.OrgSettingRepository.DeleteAsync(setting.Id, cancellationToken).ConfigureAwait(false);
        await unitOfWork.CompleteAsync(cancellationToken).ConfigureAwait(false);

        return AppResponses.Success("Tenant setting deleted successfully.", true);
    }
}
