using FluentValidation;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
namespace LP.Application.Features.Operations.StockJournal;

public sealed class JournalDeviceProofValidator : AbstractValidator<JournalDeviceProof>
{
    public JournalDeviceProofValidator()
    {
        RuleFor(x => x.WindowId).NotEmpty();
        RuleFor(x => x.DeviceId).NotEmpty();
        RuleFor(x => x.InstallationId).NotEmpty();
        RuleFor(x => x.Challenge).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Signature).NotEmpty().MaximumLength(100);
    }
}
