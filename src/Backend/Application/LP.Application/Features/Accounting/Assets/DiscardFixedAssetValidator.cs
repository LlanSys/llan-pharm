using FluentValidation;

namespace LP.Application.Features.Accounting.Assets;

public sealed class DiscardFixedAssetValidator : AbstractValidator<DiscardFixedAssetCommand>
{
    public DiscardFixedAssetValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
