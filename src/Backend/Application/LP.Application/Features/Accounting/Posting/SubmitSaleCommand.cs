using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.Accounting.Posting;

/// <summary>
/// The sales posting contract (M10). A well-formed sale is always recorded and its id returned, even when the ledger cannot post it
/// yet: it then waits in the source posting queue with the reason, and posts once that is fixed.
/// </summary>
public sealed record SubmitSaleCommand(SalePosting Sale) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
