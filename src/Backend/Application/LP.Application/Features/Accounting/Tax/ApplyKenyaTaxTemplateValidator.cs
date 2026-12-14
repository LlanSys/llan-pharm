using FluentValidation;

namespace LP.Application.Features.Accounting.Tax;

public sealed class ApplyKenyaTaxTemplateValidator : AbstractValidator<ApplyKenyaTaxTemplateCommand>
{
    public ApplyKenyaTaxTemplateValidator()
    {
        RuleFor(command => command.BookId).NotEmpty();
    }
}
