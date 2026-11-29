using LP.Application.Features.Shared.Payments.Contracts.Interfaces;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.Payments.Dtos;

using MediatR;

namespace LP.Application.Features.Shared.Payments.QueryHandlers;

internal sealed class GetPaymentCapabilitiesHandler(IPaymentProviderCatalog providerCatalog)
    : IRequestHandler<GetPaymentCapabilitiesQuery, AppResponse<IReadOnlyCollection<PaymentProviderCapabilityResponse>>>
{
    public Task<AppResponse<IReadOnlyCollection<PaymentProviderCapabilityResponse>>> Handle(
        GetPaymentCapabilitiesQuery request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(AppResponses.Success(providerCatalog.GetCapabilities()));
    }
}
