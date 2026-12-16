using FluentValidation;
using LP.SharedKernel.Features.Accounting.Cash.Dtos;

namespace LP.Application.Features.Accounting.Cash;

public sealed class StatementLayoutValidator : AbstractValidator<StatementLayoutDto>
{
    private const int MaxHeading = 60;

    public StatementLayoutValidator()
    {
        RuleFor(layout => layout.Delimiter).Must(value => value is "," or ";" or "|" or "\t").WithMessage("Separate columns with a comma, semicolon, tab or bar.");
        RuleFor(layout => layout.DateColumn).NotEmpty().MaximumLength(MaxHeading);
        RuleFor(layout => layout.DescriptionColumn).NotEmpty().MaximumLength(MaxHeading);
        RuleFor(layout => layout.DateFormat).NotEmpty().MaximumLength(40)
            .Must(format => format is null || (format.Contains('d', StringComparison.Ordinal) && format.Contains('M', StringComparison.Ordinal)
                && format.Contains('y', StringComparison.Ordinal)))
            .WithMessage("Write the date format with d, M and y, such as dd/MM/yyyy.");

        RuleFor(layout => layout.ReferenceColumn).MaximumLength(MaxHeading);
        RuleFor(layout => layout.AmountColumn).MaximumLength(MaxHeading);
        RuleFor(layout => layout.MoneyInColumn).MaximumLength(MaxHeading);
        RuleFor(layout => layout.MoneyOutColumn).MaximumLength(MaxHeading);
        RuleFor(layout => layout.StatusColumn).MaximumLength(MaxHeading);
        RuleFor(layout => layout.StatusValue).MaximumLength(MaxHeading);
        RuleFor(layout => layout)
            .Must(layout => Given(layout.AmountColumn)
                ? !Given(layout.MoneyInColumn) && !Given(layout.MoneyOutColumn)
                : Given(layout.MoneyInColumn) && Given(layout.MoneyOutColumn))
            .WithMessage("Name one amount column, or both a money in and a money out column.");

        RuleFor(layout => layout).Must(layout => Given(layout.StatusColumn) == Given(layout.StatusValue))
            .WithMessage("Name a status column together with the status to read.");
    }

    private static bool Given(string? value)
    {
        return !string.IsNullOrWhiteSpace(value);
    }
}
