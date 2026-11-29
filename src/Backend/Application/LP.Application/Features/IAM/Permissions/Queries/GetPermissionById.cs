using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Features.IAM.Permissions.Mappings;
using LP.Application.Utilities;
using LP.Domain.Features.IAM.Contracts;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Permissions.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;
using LP.Application.Features.ControlPlane.Modules;
using LP.Domain.Features.ControlPlane.Modules.Entities;

namespace LP.Application.Features.IAM.Permissions.Queries;



internal sealed class GetPermissionByIdQueryHandler(IIamUnitOfWork unitOfWork, ILogger<GetPermissionByIdQueryHandler> logger, IEffectiveModulePolicy policy)
    : IRequestHandler<GetPermissionByIdQuery, AppResponse<PermissionResponse>>
{
    public async Task<AppResponse<PermissionResponse>> Handle(GetPermissionByIdQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var access = await policy.GetAsync(cancellationToken).ConfigureAwait(false);
            var standard = access.Catalogue.FirstOrDefault(x => x.Id == query.Id && x.Kind == ModuleCatalogueKind.Permission && access.EntryAvailable(x));
            if (standard is not null) return AppResponses.Success(ModuleCatalogueMapping.ToPermissionResponse(standard));
            var permission = await unitOfWork.PermissionRepository.FindByIdAsync(query.Id, cancellationToken).ConfigureAwait(false);
            return permission is null || !access.PermissionAvailable(permission.Key)
                ? AppResponses.Failure<PermissionResponse>($"Permission {query.Id} not found.")
                : AppResponses.Success(permission.ToPermissionResponse());
        }
        catch (Exception ex)
        {
            LogDefinitions.LogPipelineException(logger, nameof(GetPermissionByIdQueryHandler), ex);
            throw;
        }
    }
}
