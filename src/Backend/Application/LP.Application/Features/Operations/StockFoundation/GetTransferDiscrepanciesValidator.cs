using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class GetTransferDiscrepanciesValidator : AbstractValidator<GetTransferDiscrepanciesQuery>
{
    public GetTransferDiscrepanciesValidator()
    {
        RuleFor(x => x.TransferId).NotEmpty();
        RuleFor(x => x.Page).InclusiveBetween(0, 10_000);
    }
}
