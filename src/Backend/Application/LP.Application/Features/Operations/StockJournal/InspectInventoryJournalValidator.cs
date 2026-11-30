using FluentValidation;
namespace LP.Application.Features.Operations.StockJournal;

public sealed class InspectInventoryJournalValidator : AbstractValidator<InspectInventoryJournalCommand>
{
    public InspectInventoryJournalValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () => { RuleFor(x => x.Request).SetValidator(new JournalDeviceProofValidator()); });
    }
}
