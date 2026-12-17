using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.Accounting.Ledger;

/// <summary>Closes a year for good. A reason goes ahead despite failed checks that can be overridden.</summary>
public sealed record CloseFiscalYearCommand(Guid BookId, int Year, string? OverrideReason = null) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
