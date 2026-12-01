namespace LP.Domain.Features.Operations.ProfessionalAccess.Enums;

[Flags]
public enum ProfessionalAction
{
    None = 0, ReviewPrescription = 1, AuthorizeSubstitution = 2, ReleaseSupply = 4, RestrictedSupply = 8
}
