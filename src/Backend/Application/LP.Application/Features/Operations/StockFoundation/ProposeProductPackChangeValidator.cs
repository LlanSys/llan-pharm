using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class ProposeProductPackChangeValidator : AbstractValidator<ProposeProductPackChangeCommand>
{
    public ProposeProductPackChangeValidator()
    {
        RuleFor(x => x.PackId).NotEmpty();
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.Action).Must(x => x is "Revise" or "Retire");
            RuleFor(x => x.Request.Reason).NotEmpty().MaximumLength(500);
            When(x => x.Request.Action == "Revise", () =>
            {
                RuleFor(x => x.Request.Name).NotEmpty().MaximumLength(100);
                RuleFor(x => x.Request.UnitsPerPack).NotNull().InclusiveBetween(1L, 1_000_000_000L);
            });

            When(x => x.Request.Action == "Retire", () =>
            {
                RuleFor(x => x.Request.Name).Null();
                RuleFor(x => x.Request.UnitsPerPack).Null();
            });
        });
    }
}
