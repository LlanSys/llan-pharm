using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.Accounting.Posting;

/// <summary>The ledger's posting contract for other contexts. It posts once per source occurrence.</summary>
public sealed record SubmitPostingCommand(PostingRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
