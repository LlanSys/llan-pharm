using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using LP.Application.Features.ControlPlane.Kyc.Commands;
using LP.Application.Features.ControlPlane.Kyc.Contracts;
using LP.SharedKernel.Dtos.Common;
namespace LP.Infrastructure.Features.ControlPlane.Kyc;

internal sealed partial class PublishKycRetentionPolicyCommandHandler(IKycRetentionService retention, ILogger<PublishKycRetentionPolicyCommandHandler> logger)
    : IRequestHandler<PublishKycRetentionPolicyCommand, AppResponse<Guid>>
{
    public async Task<AppResponse<Guid>> Handle(PublishKycRetentionPolicyCommand request, CancellationToken cancellationToken)
    {
        try { return await retention.PublishAsync(request.Request, cancellationToken).ConfigureAwait(false); }
        catch (DbUpdateConcurrencyException exception)
        {
            LogChanged(logger, exception);
            return AppResponses.Failure<Guid>("This record changed. Refresh before continuing.");
        }
    }
    [LoggerMessage(Level = LogLevel.Information, Message = "A KYC retention mutation conflicted with another operation.")]
    private static partial void LogChanged(ILogger logger, Exception exception);
}
