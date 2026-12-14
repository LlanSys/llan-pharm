using FluentValidation;

namespace LP.Application.Features.Accounting.Tax;

public sealed class PostVatSettlementValidator : AbstractValidator<PostVatSettlementCommand>
{
    public PostVatSettlementValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
