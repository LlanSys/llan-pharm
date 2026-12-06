using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed record ReviewTransferDiscrepancyCommand(Guid TransferId, Guid Id, ReviewTransferDiscrepancyRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
