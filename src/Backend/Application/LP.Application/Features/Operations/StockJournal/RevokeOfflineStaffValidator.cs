using FluentValidation;
namespace LP.Application.Features.Operations.StockJournal;

public sealed class RevokeOfflineStaffValidator : AbstractValidator<RevokeOfflineStaffCommand>
{
    public RevokeOfflineStaffValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () => { RuleFor(x => x.Id).NotEmpty(); RuleFor(x => x.Request.Reason).NotEmpty().MaximumLength(1000); });
    }
}
