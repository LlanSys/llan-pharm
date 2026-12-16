using FluentValidation;

namespace LP.Application.Features.Accounting.Cash;

public sealed class PostCashTransactionValidator : AbstractValidator<PostCashTransactionCommand>
{
    public PostCashTransactionValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
