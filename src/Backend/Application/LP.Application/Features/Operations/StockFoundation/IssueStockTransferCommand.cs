using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed record IssueStockTransferCommand(Guid Id) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
