using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Ledger;

/// <summary>
/// Maps every unmapped posting role of a book to the pharmacy chart's account, adding that account when the book lacks it.
/// Mapped roles are never changed. Books opened before a role existed use this to catch up.
/// </summary>
public sealed record CompletePostingRolesCommand(Guid BookId) : IRequest<AppResponse<PostingRoleTemplateResponse>>, INoCacheInvalidation;
