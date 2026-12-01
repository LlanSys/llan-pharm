using FluentValidation;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class RecordPrescriptionRegimenValidator : AbstractValidator<RecordPrescriptionRegimenCommand>
{
    public RecordPrescriptionRegimenValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.IntakeId).NotEmpty();
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.LineId).NotEmpty();
            RuleFor(x => x.Request.ProductId).NotEmpty();
            RuleFor(x => x.Request.ExpectedRevision).InclusiveBetween(0, int.MaxValue - 1);
            RuleFor(x => x.Request.Pattern).Must(x => x is "Standard" or "Taper" or "MultiSegment");
            RuleFor(x => x.Request.OriginalInstructions).NotEmpty().MaximumLength(2000);
            RuleFor(x => x.Request.ClarificationReference).MaximumLength(200);
            RuleFor(x => x.Request.Segments).Must(x => x is { Count: >= 1 and <= 8 })
                .WithMessage("Enter one to eight prescribed segments.");

            RuleFor(x => x.Request).Must(x => x.Segments is not null
                && (x.Pattern == "Standard" ? x.Segments.Count == 1 : x.Segments.Count >= 2))
                .WithMessage("Taper and multi-segment plans require at least two segments.");

            RuleForEach(x => x.Request.Segments).NotNull().ChildRules(segment =>
            {
                segment.RuleFor(x => x.Schedule).Must(x => x is "FixedInterval" or "Calendar" or "AsNeeded");
                segment.RuleFor(x => x.Dose).GreaterThan(0).LessThanOrEqualTo(100_000m).PrecisionScale(9, 4, true);
                segment.RuleFor(x => x.Unit).NotEmpty().MaximumLength(40);
                segment.RuleFor(x => x.Route).Must(x => x is "Oral" or "Topical" or "LeftEye" or "RightEye" or "BothEyes");
                segment.RuleFor(x => x.MealTiming).Must(x => x is "Unspecified" or "BeforeMeals" or "WithMeals" or "AfterMeals");
                segment.RuleFor(x => x.AsNeededFor).MaximumLength(120);
                segment.RuleFor(x => x).Must(HasValidSchedule)
                    .WithMessage("Enter consistent UTC segment bounds, schedule and as-needed limits.");
            });

            RuleFor(x => x.Request.Segments).Must(OrderedWithoutOverlap)
                .WithMessage("Enter the segments in chronological order without overlap.");
        });
    }

    private static bool OrderedWithoutOverlap(IReadOnlyList<PrescriptionRegimenSegment>? segments)
    {
        if (segments is null || segments.Any(segment => segment is null))
        {
            return false;
        }

        for (var index = 1; index < segments.Count; index++)
        {
            if (segments[index].StartsAt < segments[index - 1].EndsBefore)
            {
                return false;
            }
        }
        return true;
    }

    private static bool HasValidSchedule(PrescriptionRegimenSegment segment)
    {
        if (!IsMinuteUtc(segment.StartsAt) || !IsMinuteUtc(segment.EndsBefore)
            || (segment.Route != "Oral" && segment.MealTiming != "Unspecified") || segment.EndsBefore <= segment.StartsAt
            || segment.EndsBefore - segment.StartsAt > TimeSpan.FromDays(366))
        {
            return false;
        }

        var noPrn = segment.MaxIn24Hours is null && string.IsNullOrWhiteSpace(segment.AsNeededFor);
        var noCalendar = segment.Occurrences is null or { Count: 0 };
        return segment.Schedule switch
        {
            "FixedInterval" => segment.IntervalHours is >= 1 and <= 168 && noCalendar && noPrn,
            "Calendar" => segment.IntervalHours is null && noPrn
                && segment.Occurrences is { Count: >= 1 and <= 32 } calendar
                && calendar.Distinct().Count() == calendar.Count
                && calendar.All(x => IsMinuteUtc(x) && x >= segment.StartsAt && x < segment.EndsBefore),
            "AsNeeded" => segment.IntervalHours is >= 1 and <= 24 && segment.MaxIn24Hours is >= 1 and <= 24
                && !string.IsNullOrWhiteSpace(segment.AsNeededFor) && noCalendar,
            _ => false
        };
    }
    private static bool IsMinuteUtc(DateTimeOffset instant)
    {
        return instant.Offset == TimeSpan.Zero && instant.Year is >= 2000 and <= 2100
            && instant.Ticks % TimeSpan.TicksPerMinute == 0;
    }

}
