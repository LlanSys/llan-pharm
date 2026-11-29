using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
using LP.SharedKernel.Dtos.Common;
using LP.Domain.Features.IAM.Contracts;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LP.Application.Features.IAM.ReferenceData.Commands;


public sealed record DeleteReferenceCatalogItemCommand(string CatalogType, Guid Id, string UserId)
    : IRequest<AppResponse<bool>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("iam-reference-data")];
}
