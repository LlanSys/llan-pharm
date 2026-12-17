using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Assets.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Assets;

public sealed record UpdateAssetCategoryCommand(Guid Id, UpdateAssetCategoryRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
