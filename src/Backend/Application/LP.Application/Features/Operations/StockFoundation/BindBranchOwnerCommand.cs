using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed record BindBranchOwnerCommand(Guid Id, BindBranchOwnerRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
