namespace LP.Application.Features.Accounting.Posting;

/// <summary>How money was taken at the till. M-Pesa and card money sits in a clearing account until the provider settles it.</summary>
public enum SaleTenderMethod
{
    Cash,
    MpesaTill,
    Card
}
