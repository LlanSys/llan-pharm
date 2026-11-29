using LP.SharedKernel.Features.Shared.Payments.Dtos;

namespace LP.Application.Features.Shared.Payments.Contracts.Interfaces;

public interface IPaymentProviderCatalog
{
    IReadOnlyCollection<PaymentProviderCapabilityResponse> GetCapabilities();
}
