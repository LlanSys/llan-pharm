using System.Globalization;
using System.Text.RegularExpressions;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

namespace LP.Application.Features.Operations.ClinicalIntake;

internal static partial class PrescriptionRegimenCalculator
{
    internal static PrescriptionQuantityExplanation Explain(RecordPrescriptionRegimenRequest request,
        PrescriptionRegimenProduct product)
    {
        var reasons = new List<string>();
        var unit = UnitLabel(product.BaseUnit);

        for (var i = 0; i < request.Segments.Count; i++)
        {
            var segment = request.Segments[i];

            if (unit is null || UnitLabel(segment.Unit) != unit)
            {
                reasons.Add($"Segment {i + 1} dose unit '{segment.Unit}' does not match the approved product base unit '{product.BaseUnit}'. Confirm the concentration and recapture in the approved base unit.");
            }

            if (!MatchesRoute(segment.Route, product.Route))
            {
                reasons.Add($"Segment {i + 1} route does not match the reviewed formulation route '{product.Route}'.");
            }

            if (segment.AsNeededFor is { } indication && HasShorthand().IsMatch(indication))
            {
                reasons.Add($"Segment {i + 1} has unresolved shorthand in the as-needed instruction.");
            }
        }

        if (HasShorthand().IsMatch(request.OriginalInstructions)
            && string.IsNullOrWhiteSpace(request.ClarificationReference))
        {
            reasons.Add("The original instructions contain ambiguous shorthand. Record the clarification reference and the resolved structured instructions.");
        }

        if (reasons.Count > 0 || unit is null)
        {
            return new PrescriptionQuantityExplanation(null, product.BaseUnit, reasons, false, null);
        }

        var label = string.Join(Environment.NewLine, request.Segments.Select(segment => Label(segment, unit)));
        var first = request.Segments[0];

        if (request.Pattern != "Standard" || first.Schedule == "AsNeeded" || first.Route != "Oral")
        {
            reasons.Add("No automatic quantity for an as-needed, taper, multi-segment or non-oral plan. Record the reviewed total in product base units.");
            return new PrescriptionQuantityExplanation(null, unit, reasons, true, label);
        }

        var count = first.Schedule == "Calendar" ? first.Occurrences!.Count : IntervalCount(first);
        var amount = first.Dose * count;
        reasons.Add(FormattableString.Invariant($"{count} prescribed administrations × {first.Dose:0.####} {unit} = {amount:0.####} {unit}."));

        if (first.Schedule == "FixedInterval")
        {
            reasons.Add("Counts the first administration at the stated start and repeats at the prescribed interval before the exclusive end.");
        }
        else
        {
            reasons.Add("Counts only the explicitly recorded calendar administrations.");
        }

        if (amount != decimal.Truncate(amount) || amount > 1_000_000)
        {
            reasons.Add("The exact result is fractional or outside the supported whole-unit range. No rounding or confirmation is available.");
            return new PrescriptionQuantityExplanation(null, unit, reasons, false, label);
        }

        return new PrescriptionQuantityExplanation((int)amount, unit, reasons, true, label);
    }

    private static long IntervalCount(PrescriptionRegimenSegment segment)
    {
        var duration = (segment.EndsBefore - segment.StartsAt).Ticks;
        var interval = TimeSpan.FromHours(segment.IntervalHours!.Value).Ticks;
        return 1 + ((duration - 1) / interval);
    }

    private static string Label(PrescriptionRegimenSegment segment, string unit)
    {
        var route = segment.Route switch
        {
            "Oral" => "by mouth",
            "LeftEye" => "in the left eye",
            "RightEye" => "in the right eye",
            "BothEyes" => "in each eye",
            _ => "on the skin"
        };

        var start = Nairobi(segment.StartsAt);
        var end = Nairobi(segment.EndsBefore);
        var timing = segment.Schedule switch
        {
            "Calendar" => "at these times: " + string.Join(", ", segment.Occurrences!.Order().Select(Nairobi)),
            "AsNeeded" => FormattableString.Invariant(
                $"as needed for {segment.AsNeededFor!.Trim()}, from {start} until before {end}. Leave at least {segment.IntervalHours} hours between administrations and do not exceed {segment.MaxIn24Hours} administrations in 24 hours"),
            _ => FormattableString.Invariant($"every {segment.IntervalHours} hours from {start} until before {end}")
        };

        var meal = segment.MealTiming switch
        {
            "BeforeMeals" => " Take before meals.",
            "WithMeals" => " Take with meals.",
            "AfterMeals" => " Take after meals.",
            _ => ""
        };

        var unitText = segment.Dose == 1 ? unit : unit == "patch" ? "patches" : $"{unit}s";
        return FormattableString.Invariant($"{segment.Dose:0.####} {unitText} {route}, {timing}.{meal}");
    }

    private static string Nairobi(DateTimeOffset time)
    {
        return time.ToOffset(TimeSpan.FromHours(3)).ToString("yyyy-MM-dd HH:mm 'EAT'", CultureInfo.InvariantCulture);
    }

    private static string? UnitLabel(string text)
    {
        return text.Trim().ToLowerInvariant() switch
        {
            "tablet" or "tablets" => "tablet",
            "capsule" or "capsules" => "capsule",
            "ml" or "millilitre" or "milliliter" or "millilitres" => "millilitre",
            "g" or "gram" or "grams" => "gram",
            "drop" or "drops" => "drop",
            "patch" or "patches" => "patch",
            "sachet" or "sachets" => "sachet",
            "unit" or "units" => "unit",
            _ => null
        };
    }

    private static bool MatchesRoute(string expected, string configured)
    {
        var route = configured.Trim();
        return expected switch
        {
            "Oral" => route.Equals("oral", StringComparison.OrdinalIgnoreCase),
            "Topical" => route.Equals("topical", StringComparison.OrdinalIgnoreCase),
            _ => route.Equals("ophthalmic", StringComparison.OrdinalIgnoreCase)
        };
    }

    [GeneratedRegex(@"(?<![a-z0-9])(?:o\.?[dsu]|q\.?o\.?d|q\.?d|b\.?i\.?d|t\.?i\.?d|q\.?i\.?d|h\.?s)(?![a-z0-9])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HasShorthand();
}
