using FluentValidation;

namespace LP.Application.Features.Accounting.Tax;

public sealed class PrepareVatSettlementValidator : AbstractValidator<PrepareVatSettlementCommand>
{
    public PrepareVatSettlementValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.PeriodId).NotEmpty();
        });
    }
}
