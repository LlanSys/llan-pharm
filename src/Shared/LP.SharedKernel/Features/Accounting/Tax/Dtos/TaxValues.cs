namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

/// <summary>The values tax requests accept.</summary>
public static class TaxValues
{
    public const string Output = "Output";
    public const string Input = "Input";

    public static IReadOnlyList<string> Treatments { get; } = ["Standard", "ZeroRated", "Exempt", "OutOfScope"];
    public static IReadOnlyList<string> Roundings { get; } = ["HalfUp", "HalfEven"];
    public static IReadOnlyList<string> Directions { get; } = [Output, Input];
}
