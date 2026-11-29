using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.Payments.Dtos;
using MediatR;

namespace LP.Application.Features.Shared.Payments.QueryHandlers;

public sealed record GetPaymentStatusQuery(string Provider, string PaymentReference)
    : IRequest<AppResponse<PaymentStatusResponse>>, ICachableRequest
{
    public string CacheGroup => "payments";

    public string Discriminator => CacheKeys.Entity(Provider, PaymentReference);

    public string? CacheUserId => null;

    public bool IsVersioned => false;

    public bool BypassCache => true;
}
