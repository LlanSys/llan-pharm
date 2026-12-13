using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Stock;

public sealed record CreateWriteDownCommand(CreateWriteDownRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
