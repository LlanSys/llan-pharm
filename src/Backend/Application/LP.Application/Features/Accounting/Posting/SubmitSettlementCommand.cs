using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.Accounting.Posting;

/// <summary>The settlement posting contract (M11). Like a sale, a well-formed settlement is always recorded and posts once.</summary>
public sealed record SubmitSettlementCommand(SettlementPosting Settlement) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
