using HotChocolate;
using HotChocolate.Types;
using MediatR;
using LP.Api.Common.Authorization;
using LP.Api.Common.GraphQL;
using LP.Application.Features.ControlPlane.Stamps.Queries;
using LP.SharedKernel.Features.ControlPlane;
using LP.SharedKernel.Features.ControlPlane.Stamps.Dtos;

namespace LP.Api.Features.ControlPlane.Stamps.GraphQL;

[ExtendObjectType(OperationTypeNames.Query)]
internal sealed class DeploymentStampQueries
{
    [GraphQLName("deploymentStamps")]
    [RequireGraphQLPermission(PlatformPermissions.ViewStamps)]
    public async Task<IReadOnlyList<DeploymentStampResponse>> GetDeploymentStampsAsync(
        [Service] ISender sender, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetAllDeploymentStampsQuery(), cancellationToken).ConfigureAwait(false);
        return response.ToQueryResult() ?? [];
    }

    [GraphQLName("deploymentStamp")]
    [RequireGraphQLPermission(PlatformPermissions.ViewStamps)]
    public async Task<DeploymentStampResponse?> GetDeploymentStampAsync(
        Guid id, [Service] ISender sender, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetDeploymentStampByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return response.ToQueryResult();
    }
}
