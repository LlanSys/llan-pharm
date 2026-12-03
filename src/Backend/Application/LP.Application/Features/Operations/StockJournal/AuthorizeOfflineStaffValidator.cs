using FluentValidation;
namespace LP.Application.Features.Operations.StockJournal;

public sealed class AuthorizeOfflineStaffValidator : AbstractValidator<AuthorizeOfflineStaffCommand>
{
    public AuthorizeOfflineStaffValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () => { RuleFor(x => x.Request.OperationId).NotEmpty(); RuleFor(x => x.Request.WindowId).NotEmpty(); RuleFor(x => x.Request.DeviceId).NotEmpty(); RuleFor(x => x.Request.InstallationId).NotEmpty(); RuleFor(x => x.Request.PublicKey).NotEmpty().MaximumLength(200); RuleFor(x => x.Request.Challenge).NotEmpty().MaximumLength(2000); RuleFor(x => x.Request.Signature).NotEmpty().MaximumLength(100); });
    }
}
