using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.Accounting.Cash;

public sealed record DiscardCashTransactionCommand(Guid Id) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
