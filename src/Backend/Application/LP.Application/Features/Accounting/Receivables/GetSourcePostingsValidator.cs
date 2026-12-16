using FluentValidation;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;

namespace LP.Application.Features.Accounting.Receivables;

public sealed class GetSourcePostingsValidator : AbstractValidator<GetSourcePostingsQuery>
{
    public GetSourcePostingsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.Status).Must(status => SourcePostingStatuses.Filters.Contains(status, StringComparer.Ordinal))
            .WithMessage("Choose open, pending, failed or posted.");

        RuleFor(query => query.Page).InclusiveBetween(0, 10_000);
    }
}
