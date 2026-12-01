using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class ReviewCatalogProductChangeValidator : AbstractValidator<ReviewCatalogProductChangeCommand>
{
    public ReviewCatalogProductChangeValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.ChangeId).NotEmpty();
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.Evidence).NotEmpty().MaximumLength(500);
        });
    }
}
