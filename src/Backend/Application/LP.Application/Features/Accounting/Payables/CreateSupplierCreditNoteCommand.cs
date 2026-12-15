using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Payables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Payables;

public sealed record CreateSupplierCreditNoteCommand(CreateSupplierCreditNoteRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
