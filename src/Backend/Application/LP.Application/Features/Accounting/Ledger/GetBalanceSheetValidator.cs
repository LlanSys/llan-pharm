using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class GetBalanceSheetValidator : AbstractValidator<GetBalanceSheetQuery>
{
    public GetBalanceSheetValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.AsAt).Must(LedgerValidation.IsLedgerDate).WithMessage("Choose a date between 2000 and 2100.");
    }
}
