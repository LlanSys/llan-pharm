using FluentValidation;
using LP.SharedKernel.Features.ControlPlane.Kyc.Dtos;

namespace LP.Application.Features.ControlPlane.Kyc.Validators;

public sealed class ReviewKycDocumentRequestValidator : AbstractValidator<ReviewKycDocumentRequest>
{
    public ReviewKycDocumentRequestValidator()
    {
        RuleFor(request => request.Feedback).NotEmpty().MaximumLength(2000);
    }
}
