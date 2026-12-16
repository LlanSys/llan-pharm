using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Cash.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Cash;

public sealed record CreateBankMatchesCommand(Guid CashAccountId, CreateBankMatchesRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
