using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;

namespace LP.Application.Features.ControlPlane.Kyc.Commands;

public sealed record UploadKycDocumentCommand(
    Guid TenantId, string? Token, string DocumentType, string FileName, long Length, Stream Content, string? OtherDocumentName = null)
    : IRequest<AppResponse<Guid>>, INoCacheInvalidation
{
    public override string ToString()
    {
        return nameof(UploadKycDocumentCommand);
    }
}
