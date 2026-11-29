using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Features.IAM.ReferenceData.Mappings;
using LP.Application.Utilities;
using LP.Domain.Features.IAM.Contracts;
using LP.Domain.Features.IAM.ReferenceData.Entities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.ReferenceData.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LP.Application.Features.IAM.ReferenceData.Commands;


public sealed record CreateReferenceCatalogItemCommand(string CatalogType, ReferenceCatalogItemRequest Request, string UserId)
    : IRequest<AppResponse<ReferenceCatalogItemResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("iam-reference-data")];
}
