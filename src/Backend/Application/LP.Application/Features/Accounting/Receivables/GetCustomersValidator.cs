using FluentValidation;

namespace LP.Application.Features.Accounting.Receivables;

public sealed class GetCustomersValidator : AbstractValidator<GetCustomersQuery>
{
    public GetCustomersValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
