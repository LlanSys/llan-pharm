using FluentValidation;

namespace LP.Application.Features.Accounting.Assets;

public sealed class GetAssetDisposalsValidator : AbstractValidator<GetAssetDisposalsQuery>
{
    public GetAssetDisposalsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.Status).Must(AssetValidation.IsDisposalStatusFilter).WithMessage("Choose draft, posted or discarded.");
    }
}
