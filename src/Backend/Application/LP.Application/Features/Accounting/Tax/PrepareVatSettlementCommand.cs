using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Tax;

public sealed record PrepareVatSettlementCommand(PrepareVatSettlementRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
