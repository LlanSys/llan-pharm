using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Receivables;

/// <summary>
/// Tries every open sale, return and settlement again, oldest first. Run by the background worker for every tenant with Accounting,
/// and on request from the queue screen.
/// </summary>
public sealed record ProcessSourcePostingsCommand : IRequest<AppResponse<SourcePostingRunResponse>>, INoCacheInvalidation;
