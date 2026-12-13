using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class GetBranchOptionsValidator : AbstractValidator<GetBranchOptionsQuery>
{
    public GetBranchOptionsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
