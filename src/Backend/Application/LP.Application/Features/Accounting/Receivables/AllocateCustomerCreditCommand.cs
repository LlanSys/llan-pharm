using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Receivables;

public sealed record AllocateCustomerCreditCommand(AllocateCustomerCreditRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
