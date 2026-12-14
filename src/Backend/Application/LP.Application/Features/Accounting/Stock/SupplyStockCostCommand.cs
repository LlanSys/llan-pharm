using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Stock;

public sealed record SupplyStockCostCommand(Guid ItemId, SupplyStockCostRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
