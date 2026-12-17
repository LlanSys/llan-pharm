using FluentValidation;

namespace LP.Application.Features.Accounting.Assets;

public sealed class GetDepreciationValidator : AbstractValidator<GetDepreciationQuery>
{
    public GetDepreciationValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
