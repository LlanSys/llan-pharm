namespace LP.Domain.Features.Accounting.Receivables.Enums;

/// <summary>Who owes the money: a credit customer, or an insurance or medical scheme (SHA included) that pays its members' share.</summary>
public enum CustomerKind
{
    Credit,
    Scheme
}
