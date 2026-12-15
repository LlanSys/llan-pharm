using FluentValidation;

namespace LP.Application.Features.Accounting.Payables;

public sealed class PostSupplierDocumentValidator : AbstractValidator<PostSupplierDocumentCommand>
{
    public PostSupplierDocumentValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
