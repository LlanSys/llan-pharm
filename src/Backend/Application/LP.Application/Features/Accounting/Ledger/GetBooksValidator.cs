using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class GetBooksValidator : AbstractValidator<GetBooksQuery>
{
    public GetBooksValidator()
    {
        RuleFor(query => query).NotNull();
    }
}
