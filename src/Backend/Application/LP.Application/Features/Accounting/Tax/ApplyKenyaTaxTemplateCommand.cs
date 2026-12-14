using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Tax;

/// <summary>Adds the Kenya VAT codes a book does not have yet; returns how many were added.</summary>
public sealed record ApplyKenyaTaxTemplateCommand(Guid BookId) : IRequest<AppResponse<int>>, INoCacheInvalidation;
