using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Receivables;

/// <summary>
/// The live credit check sales make online before a credit sale (SRS-PAY-08). It answers for posted documents only and reserves
/// nothing: a disconnected till needs its own credit authority (M10, M11) and must not rely on an earlier answer.
/// </summary>
public sealed record GetCustomerCreditQuery(Guid CustomerId, decimal Amount) : IRequest<AppResponse<CustomerCreditResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "A credit decision must use the customer's balance as it is now.";
}
