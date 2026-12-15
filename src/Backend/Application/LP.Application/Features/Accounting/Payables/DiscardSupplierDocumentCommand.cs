using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.Accounting.Payables;

public sealed record DiscardSupplierDocumentCommand(Guid Id) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
