using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Assets.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Assets;

/// <summary>Posts every month of depreciation that is due in one set of books.</summary>
public sealed record RunDepreciationCommand(Guid BookId) : IRequest<AppResponse<DepreciationPostedResponse>>, INoCacheInvalidation;
