using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.Accounting.Receivables;

public sealed record PostCustomerReceiptCommand(Guid Id) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
