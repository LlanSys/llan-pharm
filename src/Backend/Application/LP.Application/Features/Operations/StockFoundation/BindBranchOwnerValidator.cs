using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class BindBranchOwnerValidator : AbstractValidator<BindBranchOwnerCommand>
{
    public BindBranchOwnerValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.LegalOwnerId).NotEmpty();
            RuleFor(command => command.Request.TimeZoneId).NotEmpty().MaximumLength(100).Must(FoundationValidation.IsTimeZone).WithMessage("Choose a supported time zone.");
        });
    }
}
