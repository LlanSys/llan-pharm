using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Tax;

/// <summary>Records that the tax owner checked the code's eTIMS tax type against the specification.</summary>
public sealed record ConfirmKraMappingCommand(Guid Id) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
