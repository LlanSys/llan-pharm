using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Assets.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Assets;

/// <summary>Adds the pharmacy chart's asset categories that the book does not have yet and returns how many were added.</summary>
public sealed record ApplyAssetCategoryTemplateCommand(Guid BookId) : IRequest<AppResponse<int>>, INoCacheInvalidation;
