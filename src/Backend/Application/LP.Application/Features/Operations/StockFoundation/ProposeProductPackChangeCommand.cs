using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed record ProposeProductPackChangeCommand(Guid PackId, ProposeProductPackChangeRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
