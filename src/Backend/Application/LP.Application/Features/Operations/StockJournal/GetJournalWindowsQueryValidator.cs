using FluentValidation;
namespace LP.Application.Features.Operations.StockJournal;

public sealed class GetJournalWindowsQueryValidator : AbstractValidator<GetJournalWindowsQuery>
{
    public GetJournalWindowsQueryValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(0, 1000);
    }
}
