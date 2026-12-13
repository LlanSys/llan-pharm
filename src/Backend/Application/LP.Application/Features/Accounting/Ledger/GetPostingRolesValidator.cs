using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class GetPostingRolesValidator : AbstractValidator<GetPostingRolesQuery>
{
    public GetPostingRolesValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
