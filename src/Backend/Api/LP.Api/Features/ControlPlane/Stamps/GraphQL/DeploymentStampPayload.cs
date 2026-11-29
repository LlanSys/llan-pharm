using HotChocolate;
using LP.Api.Common.GraphQL;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Stamps.Dtos;

namespace LP.Api.Features.ControlPlane.Stamps.GraphQL;

public sealed record DeploymentStampPayload(DeploymentStampResponse? Stamp, IReadOnlyList<GraphQLUserError> Errors)
{
    [GraphQLIgnore]
    internal static DeploymentStampPayload From(AppResponse<DeploymentStampResponse> response)
    {
        var (stamp, errors) = response.ToMutationResult();
        return new(stamp, errors);
    }
}
