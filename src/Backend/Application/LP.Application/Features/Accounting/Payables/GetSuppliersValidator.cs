using FluentValidation;

namespace LP.Application.Features.Accounting.Payables;

public sealed class GetSuppliersValidator : AbstractValidator<GetSuppliersQuery>
{
    public GetSuppliersValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
