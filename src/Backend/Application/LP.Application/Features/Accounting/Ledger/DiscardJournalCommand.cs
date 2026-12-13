using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Ledger;

public sealed record DiscardJournalCommand(Guid Id) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
