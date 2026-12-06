using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using MediatR;
namespace LP.Application.Features.Operations.StockAuthority;

public sealed record IssueStockAllocationCommand(IssueStockAllocationRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
