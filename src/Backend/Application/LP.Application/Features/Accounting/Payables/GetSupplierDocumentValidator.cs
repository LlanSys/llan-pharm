using FluentValidation;

namespace LP.Application.Features.Accounting.Payables;

public sealed class GetSupplierDocumentValidator : AbstractValidator<GetSupplierDocumentQuery>
{
    public GetSupplierDocumentValidator()
    {
        RuleFor(query => query.Id).NotEmpty();
    }
}
