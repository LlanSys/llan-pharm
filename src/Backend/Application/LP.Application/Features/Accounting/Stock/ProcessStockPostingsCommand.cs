using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Stock;

/// <summary>
/// Reads new stock occurrences from Operations into the posting queue, then values and posts open items in order. Run
/// by the background worker for every tenant with Accounting, and on request from the exceptions screen.
/// </summary>
public sealed record ProcessStockPostingsCommand : IRequest<AppResponse<StockPostingRunResponse>>, INoCacheInvalidation;
