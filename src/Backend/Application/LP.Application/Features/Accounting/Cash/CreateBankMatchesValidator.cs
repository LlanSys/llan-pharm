using FluentValidation;
using LP.SharedKernel.Features.Accounting.Cash.Dtos;

namespace LP.Application.Features.Accounting.Cash;

public sealed class CreateBankMatchesValidator : AbstractValidator<CreateBankMatchesCommand>
{
    public CreateBankMatchesValidator()
    {
        RuleFor(command => command.CashAccountId).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.Matches).Must(matches => matches is { Count: >= 1 and <= 500 }).WithMessage("Save 1 to 500 matches at a time.");
            RuleForEach(command => command.Request.Matches)
                .Must(match => match is { StatementLineIds: not null, LedgerLineIds: not null }
                    && match.StatementLineIds.Count + match.LedgerLineIds.Count is >= 2 and <= 200)
                .WithMessage("A match has 2 to 200 lines.");

            RuleFor(command => command.Request.Matches).Must(NamesEachLineOnce).WithMessage("Use each line once.");
        });
    }

    private static bool NamesEachLineOnce(IReadOnlyList<BankMatchGroup>? matches)
    {
        var ids = (matches ?? []).Where(match => match is { StatementLineIds: not null, LedgerLineIds: not null })
            .SelectMany(match => match.StatementLineIds.Concat(match.LedgerLineIds)).ToArray();

        return ids.Distinct().Count() == ids.Length;
    }
}
