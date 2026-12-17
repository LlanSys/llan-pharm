using FluentValidation;
using LP.Application.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Assets;

public sealed class GetAssetReconciliationValidator : AbstractValidator<GetAssetReconciliationQuery>
{
    public GetAssetReconciliationValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.AsAt).Must(LedgerValidation.IsLedgerDate);
    }
}
