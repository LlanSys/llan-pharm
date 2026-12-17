using FluentValidation;

namespace LP.Application.Features.Accounting.Assets;

public sealed class DiscardAssetDisposalValidator : AbstractValidator<DiscardAssetDisposalCommand>
{
    public DiscardAssetDisposalValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
