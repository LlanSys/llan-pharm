using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.Accounting.Ledger;

/// <summary>Closes a month. A reason goes ahead despite failed checks that can be overridden.</summary>
public sealed record ClosePeriodCommand(Guid Id, string? OverrideReason = null) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
