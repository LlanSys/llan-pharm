using FluentValidation;
namespace LP.Application.Features.Operations.StockJournal;

public sealed class UploadInventoryJournalValidator : AbstractValidator<UploadInventoryJournalCommand>
{
    public UploadInventoryJournalValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () => { RuleFor(x => x.Request.Proof).NotNull().SetValidator(new JournalDeviceProofValidator()); RuleFor(x => x.Request.Entries).NotNull().Must(x => x is { Count: >= 1 and <= 50 }); RuleForEach(x => x.Request.Entries).NotNull().ChildRules(v => { v.RuleFor(x => x.Payload).NotEmpty().MaximumLength(40000); v.RuleFor(x => x.Signature).NotEmpty().MaximumLength(100); }); });
    }
}
