using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.Payments.Dtos;

namespace LP.Application.Features.Shared.Payments.Contracts.Interfaces;

public interface IPaymentWebhookVerifier
{
    Task<AppResponse<PaymentWebhookVerificationResponse>> VerifyAsync(
        string provider,
        string payload,
        string signatureHeader,
        CancellationToken cancellationToken = default);
}
