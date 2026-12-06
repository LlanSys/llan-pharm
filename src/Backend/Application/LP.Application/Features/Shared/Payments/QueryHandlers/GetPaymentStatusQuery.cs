using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.Payments.Dtos;
using MediatR;

namespace LP.Application.Features.Shared.Payments.QueryHandlers;

public sealed record GetPaymentStatusQuery(string Provider, string PaymentReference)
    : IRequest<AppResponse<PaymentStatusResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Payment state is written by provider callbacks and background jobs and must show current state.";




}
