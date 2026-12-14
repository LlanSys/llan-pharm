namespace LP.Domain.Features.Accounting.Stock;

public static class ValuationErrors
{
    public const string UnknownCost = "This product has no cost yet. Enter its unit cost on the exception to post it.";
    public const string NegativeQuantity = "This would take more stock out than the valuation holds. Check that earlier stock postings went through.";
}
