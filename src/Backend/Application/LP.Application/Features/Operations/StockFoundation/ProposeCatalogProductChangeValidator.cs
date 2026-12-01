using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class ProposeCatalogProductChangeValidator : AbstractValidator<ProposeCatalogProductChangeCommand>
{
    public ProposeCatalogProductChangeValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.ExpectedVersion).InclusiveBetween(1, int.MaxValue - 1);
            RuleFor(x => x.Request.Action).Must(x => x is "Revise" or "Retire");
            RuleFor(x => x.Request.Reason).NotEmpty().MaximumLength(500);
            When(x => x.Request.Action == "Revise", () =>
            {
                RuleFor(x => x.Request.Terms).NotNull();
                When(x => x.Request.Terms is not null, () =>
                {
                    RuleFor(x => x.Request.Terms!.Name).NotEmpty().MaximumLength(160);
                    RuleFor(x => x.Request.Terms!.Source).NotEmpty().MaximumLength(160);
                    RuleFor(x => x.Request.Terms!.SourceVersion).NotEmpty().MaximumLength(80);
                    RuleFor(x => x.Request.Terms!.PermittedUse).NotEmpty().MaximumLength(240);
                    RuleFor(x => x.Request.Terms!.SealedContainerUnits).InclusiveBetween(1L, 1_000_000_000L);
                    RuleFor(x => x.Request.Terms!.SupplyPackUnits).InclusiveBetween(1L, 1_000_000_000L);
                });
            });

            When(x => x.Request.Action == "Retire", () => RuleFor(x => x.Request.Terms).Null());
        });
    }
}
