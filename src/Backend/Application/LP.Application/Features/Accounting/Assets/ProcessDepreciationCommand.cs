using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Assets.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Assets;

/// <summary>The scheduled job: posts what is due in every set of books that has had no depreciation run today.</summary>
public sealed record ProcessDepreciationCommand : IRequest<AppResponse<DepreciationSweepResponse>>, INoCacheInvalidation;
